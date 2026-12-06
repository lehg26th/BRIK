using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Web;
using System.Web.Caching;
using System.Web.UI;
using System.Web.UI.WebControls;
using BRIK.Application.Common;
using BRIK.Application.Problems;
using BRIK.Application.Statistics;
using BRIK.Domain.Enums;
using BRIK.ViewModels;

namespace BRIK
{
    /// <summary>
    /// Home page. Loads aggregate platform statistics via <see cref="IStatsService"/> and
    /// featured problems by difficulty tier via <see cref="IProblemQueries"/>.
    /// </summary>
    public partial class _Default : Page
    {
        private const int FeaturedPerTier = 3;
        private const string HomeCacheKey = "BRIK:Home:Snapshot";

        private static readonly TimeSpan CacheDuration = TimeSpan.FromSeconds(60);
        private static readonly SemaphoreSlim CacheRefreshLock = new SemaphoreSlim(1, 1);

        private static readonly IReadOnlyList<Difficulty> TierOrder =
            Array.AsReadOnly(new[] { Difficulty.Easy, Difficulty.Medium, Difficulty.Hard });

        private readonly IStatsService _stats;
        private readonly IProblemQueries _problems;

        public _Default(IStatsService stats, IProblemQueries problems)
        {
            if (stats == null) throw new ArgumentNullException("stats");
            if (problems == null) throw new ArgumentNullException("problems");

            _stats = stats;
            _problems = problems;
        }

        protected void Page_Init(object sender, EventArgs e)
        {
            // Dark, grid-background look of the home page (landing.css is linked in HeadContent).
            Master.UseLandingLayout();
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                RegisterAsyncTask(new PageAsyncTask(LoadAsync));
            }
        }

        protected void rptTiers_ItemDataBound(object sender, RepeaterItemEventArgs e)
        {
            if (e.Item.ItemType != ListItemType.Item && e.Item.ItemType != ListItemType.AlternatingItem)
            {
                return;
            }

            var tier = e.Item.DataItem as TierItem;
            if (tier == null) return;

            var rptProblems = e.Item.FindControl("rptTierProblems") as Repeater;
            if (rptProblems == null) return;

            rptProblems.DataSource = tier.Problems ?? Array.Empty<ProblemListItemDto>();
            rptProblems.DataBind();
        }

        protected string ProblemUrl(string slug)
        {
            return ResolveUrl("~/Problems/Detail.aspx?slug=" + Uri.EscapeDataString(slug ?? string.Empty));
        }

        protected string DifficultyUrl(Difficulty difficulty)
        {
            return ResolveUrl("~/Problems/?difficulty=" + Uri.EscapeDataString(difficulty.ToString()));
        }

        protected static string FormatAcceptanceRate(double rate)
        {
            return rate.ToString("0.0%", CultureInfo.CurrentCulture);
        }

        protected static string FormatNumber(int value)
        {
            return value.ToString("N0", CultureInfo.CurrentCulture);
        }

        private async Task LoadAsync(CancellationToken cancellationToken)
        {
            HomeSnapshot snapshot = await GetOrRefreshSnapshotAsync(cancellationToken);

            rptStats.DataSource = BuildStats(snapshot.Stats);
            rptStats.DataBind();

            rptTiers.DataSource = snapshot.Tiers;
            rptTiers.DataBind();
        }

        private async Task<HomeSnapshot> GetOrRefreshSnapshotAsync(CancellationToken cancellationToken)
        {
            Cache cache = HttpRuntime.Cache;
            HomeSnapshot cached = cache[HomeCacheKey] as HomeSnapshot;
            if (cached != null)
            {
                return cached;
            }

            // Serialize cold/expired refreshes so concurrent requests do not stampede the database.
            await CacheRefreshLock.WaitAsync(cancellationToken);
            try
            {
                cached = cache[HomeCacheKey] as HomeSnapshot;
                if (cached != null)
                {
                    return cached;
                }

                HomeSnapshot fresh = await FetchHomeSnapshotAsync(cancellationToken);
                cache.Insert(
                    HomeCacheKey,
                    fresh,
                    null,
                    DateTime.UtcNow.Add(CacheDuration),
                    Cache.NoSlidingExpiration);
                return fresh;
            }
            finally
            {
                CacheRefreshLock.Release();
            }
        }

        private async Task<HomeSnapshot> FetchHomeSnapshotAsync(CancellationToken cancellationToken)
        {
            SiteStatsDto stats = ClonePublicStats(await _stats.GetSiteStatsAsync(cancellationToken));

            var tiers = new List<TierItem>(TierOrder.Count);
            foreach (Difficulty difficulty in TierOrder)
            {
                PagedResult<ProblemListItemDto> result = await _problems.SearchAsync(
                    new ProblemFilter(difficulty),
                    0,
                    FeaturedPerTier,
                    cancellationToken);

                IReadOnlyList<ProblemListItemDto> items = result != null ? result.Items : null;
                ProblemListItemDto[] publicProblems = (items ?? Array.Empty<ProblemListItemDto>())
                    .Where(item => item != null)
                    .Select(ToPublicProblemSummary)
                    .ToArray();

                tiers.Add(new TierItem
                {
                    Difficulty = difficulty,
                    CssKey = difficulty.ToString().ToLowerInvariant(),
                    DifficultyLabel = difficulty.ToString(),
                    Points = (int)difficulty,
                    ProblemCount = CountFor(stats, difficulty),
                    Summary = GetTierSummary(difficulty),
                    Problems = Array.AsReadOnly(publicProblems)
                });
            }

            return new HomeSnapshot(stats, tiers.AsReadOnly());
        }

        private static SiteStatsDto ClonePublicStats(SiteStatsDto stats)
        {
            if (stats == null)
            {
                return new SiteStatsDto { Languages = Array.Empty<string>() };
            }

            IReadOnlyList<string> languages = stats.Languages ?? Array.Empty<string>();
            return new SiteStatsDto
            {
                TotalProblems = stats.TotalProblems,
                EasyProblems = stats.EasyProblems,
                MediumProblems = stats.MediumProblems,
                HardProblems = stats.HardProblems,
                Languages = Array.AsReadOnly(languages.ToArray()),
                JudgedSubmissions = stats.JudgedSubmissions,
                RankedUsers = stats.RankedUsers
            };
        }

        private static ProblemListItemDto ToPublicProblemSummary(ProblemListItemDto item)
        {
            // Strip per-user solve status so one visitor's flags never enter the shared cache.
            IReadOnlyList<string> tags = item.Tags ?? Array.Empty<string>();
            return new ProblemListItemDto
            {
                Id = item.Id,
                Title = item.Title,
                Slug = item.Slug,
                Difficulty = item.Difficulty,
                Tags = Array.AsReadOnly(tags.ToArray()),
                AcceptanceRate = item.AcceptanceRate
            };
        }

        private sealed class HomeSnapshot
        {
            public HomeSnapshot(SiteStatsDto stats, IReadOnlyList<TierItem> tiers)
            {
                Stats = stats;
                Tiers = tiers;
            }

            public SiteStatsDto Stats { get; }

            public IReadOnlyList<TierItem> Tiers { get; }
        }

        private static int CountFor(SiteStatsDto stats, Difficulty difficulty)
        {
            switch (difficulty)
            {
                case Difficulty.Easy:
                    return stats.EasyProblems;
                case Difficulty.Medium:
                    return stats.MediumProblems;
                case Difficulty.Hard:
                    return stats.HardProblems;
                default:
                    return 0;
            }
        }

        private static string GetTierSummary(Difficulty difficulty)
        {
            switch (difficulty)
            {
                case Difficulty.Easy:
                    return "Làm quen mảng, chuỗi, hash table";
                case Difficulty.Medium:
                    return "Quy hoạch động, hai con trỏ, ngăn xếp";
                case Difficulty.Hard:
                    return "Cấu trúc dữ liệu & thuật toán nâng cao";
                default:
                    return string.Empty;
            }
        }

        private static List<StatItem> BuildStats(SiteStatsDto stats)
        {
            IReadOnlyList<string> languages = stats.Languages ?? Array.Empty<string>();
            return new List<StatItem>
            {
                new StatItem
                {
                    Value = FormatNumber(stats.TotalProblems),
                    Label = "bài toán",
                    Caption = string.Format(
                        CultureInfo.CurrentCulture,
                        "{0} Easy · {1} Medium · {2} Hard",
                        FormatNumber(stats.EasyProblems),
                        FormatNumber(stats.MediumProblems),
                        FormatNumber(stats.HardProblems))
                },
                new StatItem
                {
                    Value = FormatNumber(languages.Count),
                    Label = "ngôn ngữ",
                    Caption = string.Join(", ", languages)
                },
                new StatItem
                {
                    Value = FormatNumber(stats.JudgedSubmissions),
                    Label = "bài nộp đã chấm",
                    Caption = "AC, WA, TLE, MLE, RE, CE"
                },
                new StatItem
                {
                    Value = FormatNumber(stats.RankedUsers),
                    Label = "người trên bảng xếp hạng",
                    Caption = "cập nhật sau mỗi bài AC"
                }
            };
        }
    }
}
