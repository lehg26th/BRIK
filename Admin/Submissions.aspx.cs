using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using System.Web;
using System.Web.UI;
using BRIK.Application.Admin;
using BRIK.Application.Common;
using BRIK.Domain.Enums;

namespace BRIK.Admin
{
    /// <summary>
    /// Admin platform-wide submission history page (/Admin/Submissions.aspx, F-43).
    /// Read-only listing delegating authorization and queries to Application services.
    /// </summary>
    public partial class Submissions : Page
    {
        private readonly IAdminSubmissionQueries _queries;

        protected Submissions()
        {
        }

        public Submissions(IAdminSubmissionQueries queries)
        {
            if (queries == null) throw new ArgumentNullException("queries");
            _queries = queries;
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            AdminMaster adminMaster = Master as AdminMaster;
            if (adminMaster != null)
            {
                adminMaster.SetBreadcrumb("Toàn bộ bài nộp", "Hệ thống", "~/Admin/Submissions.aspx");
            }

            if (!IsPostBack)
            {
                RegisterAsyncTask(new PageAsyncTask(LoadSubmissionsAsync));
            }
        }

        protected static string GetVerdictFilterValue(AdminSubmissionListItemDto item)
        {
            if (item == null || item.Status != SubmissionStatus.Completed || !item.Verdict.HasValue)
            {
                return "Pending";
            }

            return item.Verdict.Value.ToString();
        }

        private async Task LoadSubmissionsAsync(CancellationToken cancellationToken)
        {
            if (_queries == null)
            {
                throw new InvalidOperationException("IAdminSubmissionQueries dependency was not injected.");
            }

            Result<IReadOnlyList<AdminSubmissionListItemDto>> result =
                await _queries.GetSubmissionsAsync(AdminSubmissionQueries.DefaultTake, cancellationToken);

            if (result.IsFailure)
            {
                if (result.Error.Type == ErrorType.Forbidden)
                {
                    throw new HttpException(404, "Page not found.");
                }

                ShowError(result.Error.Message);
                rptSubmissions.Visible = false;
                pnlNoSubmissions.Visible = false;
                return;
            }

            ClearError();
            BindSubmissions(result.Value);
        }

        private void BindSubmissions(IReadOnlyList<AdminSubmissionListItemDto> items)
        {
            if (items == null || items.Count == 0)
            {
                rptSubmissions.Visible = false;
                pnlNoSubmissions.Visible = true;
                return;
            }

            pnlNoSubmissions.Visible = false;
            rptSubmissions.Visible = true;
            rptSubmissions.DataSource = items;
            rptSubmissions.DataBind();
        }

        private void ClearError()
        {
            pnlError.Visible = false;
            litError.Text = string.Empty;
        }

        private void ShowError(string message)
        {
            pnlError.Visible = true;
            litError.Text = message ?? "Không thể tải danh sách bài nộp.";
        }
    }
}
