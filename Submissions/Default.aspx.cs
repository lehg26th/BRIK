using System;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using System.Web;
using System.Web.UI;
using BRIK.Application.Submissions;

namespace BRIK.Submissions
{
    public partial class Default : Page
    {
        private readonly SubmissionHistoryQueries _queries;

        public int TotalSubmissions { get; private set; }
        public int AcceptedSubmissions { get; private set; }
        public string AcceptanceRate { get; private set; } = "0%";
        public string CardSummaryText { get; private set; } = string.Empty;

        protected Default()
        {
        }

        public Default(SubmissionHistoryQueries queries)
        {
            if (queries == null) throw new ArgumentNullException("queries");
            _queries = queries;
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                RegisterAsyncTask(new PageAsyncTask(LoadSubmissionsAsync));
            }
        }

        private async Task LoadSubmissionsAsync(CancellationToken cancellationToken)
        {
            var result = await _queries.GetMineAsync(SubmissionHistoryQueries.DefaultTake, cancellationToken);
            if (result.IsFailure)
            {
                throw new HttpException(403, "Forbidden.");
            }

            SubmissionHistoryDto history = result.Value;
            TotalSubmissions = history.TotalSubmissions;
            AcceptedSubmissions = history.AcceptedSubmissions;
            AcceptanceRate = history.AcceptanceRatePercent.ToString(CultureInfo.InvariantCulture) + "%";

            bool hasItems = history.Items.Count > 0;
            CardSummaryText = hasItems
                ? history.TotalSubmissions.ToString(CultureInfo.InvariantCulture) + " lượt nộp gần nhất"
                : string.Empty;
            rptSubmissions.Visible = hasItems;
            pnlNoData.Visible = !hasItems;

            if (hasItems)
            {
                rptSubmissions.DataSource = history.Items;
                rptSubmissions.DataBind();
            }
        }
    }
}
