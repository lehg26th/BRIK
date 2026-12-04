using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using System.Web.UI;
using BRIK.Application.Abstractions;
using BRIK.Application.Statistics;
using BRIK.ViewModels;

namespace BRIK
{
    /// <summary>
    /// Home page. Loads aggregate platform statistics via <see cref="IStatsService"/> and
    /// leaves featured problems/tiers/podium sections static until T12/T37.
    /// </summary>
    public partial class _Default : Page
    {
        private readonly ICurrentUser _currentUser;
        private readonly IStatsService _stats;

        public _Default(ICurrentUser currentUser, IStatsService stats)
        {
            if (currentUser == null) throw new ArgumentNullException("currentUser");
            if (stats == null) throw new ArgumentNullException("stats");
            _currentUser = currentUser;
            _stats = stats;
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
                RegisterAsyncTask(new PageAsyncTask(LoadStatsAsync));
            }
        }

        private async Task LoadStatsAsync(CancellationToken cancellationToken)
        {
            SiteStatsDto stats = await _stats.GetSiteStatsAsync(cancellationToken);
            rptStats.DataSource = BuildStats(stats);
            rptStats.DataBind();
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

        private static string FormatNumber(int value)
        {
            return value.ToString("N0", CultureInfo.CurrentCulture);
        }
    }
}
