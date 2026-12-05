using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using System.Web.UI;
using System.Web.UI.WebControls;
using BRIK.Application.Abstractions;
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

        private static readonly IReadOnlyList<Difficulty> TierOrder =
            Array.AsReadOnly(new[] { Difficulty.Easy, Difficulty.Medium, Difficulty.Hard });

        private readonly ICurrentUser _currentUser;
        private readonly IStatsService _stats;
        private readonly IProblemQueries _problems;

        public _Default(ICurrentUser currentUser, IStatsService stats, IProblemQueries problems)
        {
            if (currentUser == null) throw new ArgumentNullException("currentUser");
            if (stats == null) throw new ArgumentNullException("stats");
            if (problems == null) throw new ArgumentNullException("problems");

            _currentUser = currentUser;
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
            // "Create account" call-to-action only makes sense for guests.
            phCtaRegister.Visible = !_currentUser.IsAuthenticated;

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
            SiteStatsDto stats = await _stats.GetSiteStatsAsync(cancellationToken);

            var tiers = new List<TierItem>(TierOrder.Count);
            foreach (Difficulty difficulty in TierOrder)
            {
                PagedResult<ProblemListItemDto> result = await _problems.SearchAsync(
                    new ProblemFilter(difficulty),
                    0,
                    FeaturedPerTier,
                    cancellationToken);

                tiers.Add(new TierItem
                {
                    Difficulty = difficulty,
                    CssKey = difficulty.ToString().ToLowerInvariant(),
                    DifficultyLabel = difficulty.ToString(),
                    Points = (int)difficulty,
                    ProblemCount = CountFor(stats, difficulty),
                    Summary = GetTierSummary(difficulty),
                    Problems = result.Items
                });
            }

            rptStats.DataSource = BuildStats(stats);
            rptStats.DataBind();

            rptTiers.DataSource = tiers;
            rptTiers.DataBind();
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
