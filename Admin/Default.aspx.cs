using System;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using System.Web;
using System.Web.UI;
using System.Web.UI.HtmlControls;
using BRIK.Application.Admin;
using BRIK.Application.Common;

namespace BRIK.Admin
{
    /// <summary>
    /// Admin dashboard overview page (/Admin/Default.aspx).
    /// Thin Web Forms code-behind delegating aggregate queries and authorization checks to Application.
    /// </summary>
    public partial class Default : Page
    {
        private const int HighQueueThreshold = 10;

        private readonly IAdminOverviewQueries _queries;

        protected Default()
        {
        }

        public Default(IAdminOverviewQueries queries)
        {
            if (queries == null) throw new ArgumentNullException("queries");
            _queries = queries;
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            AdminMaster adminMaster = Master as AdminMaster;
            if (adminMaster != null)
            {
                adminMaster.SetBreadcrumb("Tổng quan");
            }

            if (!IsPostBack)
            {
                RegisterAsyncTask(new PageAsyncTask(LoadOverviewAsync));
            }
        }

        private async Task LoadOverviewAsync(CancellationToken cancellationToken)
        {
            if (_queries == null)
            {
                throw new InvalidOperationException("IAdminOverviewQueries dependency was not injected.");
            }

            Result<AdminOverviewDto> result = await _queries.GetOverviewAsync(cancellationToken);
            if (result.IsFailure)
            {
                if (result.Error.Type == ErrorType.Forbidden)
                {
                    throw new HttpException(404, "Page not found.");
                }

                ShowError(result.Error.Message);
                pnlOverview.Visible = false;
                return;
            }

            if (result.Value == null)
            {
                ShowError("Không thể tải dữ liệu tổng quan.");
                pnlOverview.Visible = false;
                return;
            }

            ClearError();
            pnlOverview.Visible = true;
            BindOverview(result.Value);
        }

        private void BindOverview(AdminOverviewDto dto)
        {
            litProblemCount.Text = dto.TotalProblems.ToString(CultureInfo.InvariantCulture);
            litPublishedCount.Text = dto.PublishedProblems.ToString(CultureInfo.InvariantCulture);
            litDraftCount.Text = dto.DraftProblems.ToString(CultureInfo.InvariantCulture);
            litArchivedCount.Text = dto.ArchivedProblems.ToString(CultureInfo.InvariantCulture);

            litUserCount.Text = dto.TotalUsers.ToString(CultureInfo.InvariantCulture);
            litAdminUserCount.Text = dto.AdminUsers.ToString(CultureInfo.InvariantCulture);
            litLockedUserCount.Text = dto.LockedUsers.ToString(CultureInfo.InvariantCulture);

            litSubmissionCount.Text = dto.TotalSubmitCount.ToString(CultureInfo.InvariantCulture);
            litCompletedSubmitCount.Text = dto.CompletedSubmitCount.ToString(CultureInfo.InvariantCulture);
            litAcceptanceRate.Text = dto.AcceptanceRatePercent.ToString(CultureInfo.InvariantCulture);

            litTagCount.Text = dto.TotalTags.ToString(CultureInfo.InvariantCulture);

            BindSystemStatus(dto);
        }

        private void BindSystemStatus(AdminOverviewDto dto)
        {
            litSystemCheckedAt.Text = string.Format(
                CultureInfo.InvariantCulture,
                "Lúc {0}",
                dto.CheckedAtUtc.ToLocalTime().ToString("HH:mm:ss", CultureInfo.InvariantCulture));

            bool highQueue = dto.PendingCount > HighQueueThreshold;

            litJudgeStatus.Text = dto.RunningCount > 0
                ? string.Format(CultureInfo.InvariantCulture, "{0} đang chấm", dto.RunningCount)
                : "Sẵn sàng";
            SetDotState(dotJudgeStatus, "online");

            litDbStatus.Text = string.Format(
                CultureInfo.InvariantCulture,
                "Kết nối ({0} ms)",
                dto.DbLatencyMs);
            SetDotState(dotDbStatus, "online");

            litQueueStatus.Text = (dto.PendingCount == 0 && dto.RunningCount == 0)
                ? "0 chờ"
                : string.Format(CultureInfo.InvariantCulture, "{0} chờ, {1} chạy", dto.PendingCount, dto.RunningCount);
            SetDotState(dotQueueStatus, highQueue ? "warn" : "online");
        }

        private static void SetDotState(HtmlGenericControl dot, string state)
        {
            dot.Attributes["class"] = "adm-dot adm-dot--" + state;
        }

        private void ClearError()
        {
            pnlError.Visible = false;
            litError.Text = string.Empty;
        }

        private void ShowError(string message)
        {
            pnlError.Visible = true;
            litError.Text = message ?? "Không thể xử lý yêu cầu.";
        }
    }
}
