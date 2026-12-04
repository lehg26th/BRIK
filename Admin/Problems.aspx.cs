using System;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using System.Web;
using System.Web.UI;
using BRIK.Application.Admin;
using BRIK.Application.Common;
using BRIK.Application.Statistics;

namespace BRIK.Admin
{
    /// <summary>
    /// Admin landing/problems shell protected by two layers (F-05, NF-25):
    /// layer 1 is Web.config &lt;location path="Admin"&gt;; layer 2 is <see cref="IAdminAccessService"/>.
    /// </summary>
    public partial class Problems : Page
    {
        private readonly IAdminAccessService _adminAccess;

        protected Problems()
        {
        }

        public Problems(IAdminAccessService adminAccess)
        {
            if (adminAccess == null) throw new ArgumentNullException("adminAccess");
            _adminAccess = adminAccess;
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                RegisterAsyncTask(new PageAsyncTask(LoadOverviewAsync));
            }
        }

        private async Task LoadOverviewAsync(CancellationToken cancellationToken)
        {
            Result<SiteStatsDto> result = await _adminAccess.GetOverviewAsync(cancellationToken);
            if (result.IsFailure)
            {
                throw new HttpException(404, "Page not found.");
            }

            SiteStatsDto stats = result.Value;
            litPublishedProblems.Text = FormatNumber(stats.TotalProblems);
            litDifficultyBreakdown.Text = string.Format(
                CultureInfo.CurrentCulture,
                "{0} Easy · {1} Medium · {2} Hard",
                FormatNumber(stats.EasyProblems),
                FormatNumber(stats.MediumProblems),
                FormatNumber(stats.HardProblems));
            litJudgedSubmissions.Text = FormatNumber(stats.JudgedSubmissions);
            litRankedUsers.Text = FormatNumber(stats.RankedUsers);
        }

        private static string FormatNumber(int value)
        {
            return value.ToString("N0", CultureInfo.CurrentCulture);
        }
    }
}
