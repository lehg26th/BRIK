using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;
using BRIK.Application.Admin;
using BRIK.Application.Common;
using BRIK.Common;
using BRIK.Controls;
using BRIK.Domain.Enums;

namespace BRIK.Admin
{
    /// <summary>
    /// Admin problem management list page (/Admin/Problems.aspx, F-16, F-18, UC-11).
    /// Thin UI code-behind delegating reads, status transitions, and authorization checks to Application services.
    /// </summary>
    public partial class Problems : Page
    {
        protected const string CommandPublishProblem = "PublishProblem";
        protected const string CommandArchiveProblem = "ArchiveProblem";

        private readonly IAdminProblemQueries _queries;
        private readonly IAdminProblemService _service;

        protected Problems()
        {
        }

        public Problems(IAdminProblemQueries queries, IAdminProblemService service)
        {
            if (queries == null) throw new ArgumentNullException("queries");
            if (service == null) throw new ArgumentNullException("service");

            _queries = queries;
            _service = service;
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            AdminMaster adminMaster = Master as AdminMaster;
            if (adminMaster != null)
            {
                adminMaster.SetBreadcrumb("Danh sách bài toán", "Quản lý bài toán", "~/Admin/Problems.aspx");
            }

            if (!IsPostBack)
            {
                RegisterAsyncTask(new PageAsyncTask(ct => LoadProblemsAsync(ct, preserveError: false)));
            }
        }

        protected void RptProblems_ItemDataBound(object sender, RepeaterItemEventArgs e)
        {
            if (e.Item.ItemType != ListItemType.Item && e.Item.ItemType != ListItemType.AlternatingItem)
            {
                return;
            }

            AdminProblemListItemDto item = e.Item.DataItem as AdminProblemListItemDto;
            if (item == null)
            {
                return;
            }

            DifficultyBadge badge = e.Item.FindControl("ucDifficulty") as DifficultyBadge;
            if (badge != null)
            {
                badge.Difficulty = item.Difficulty;
            }

            LinkButton btnTransitionStatus = e.Item.FindControl("btnTransitionStatus") as LinkButton;
            if (btnTransitionStatus != null)
            {
                ConfigureTransitionButton(btnTransitionStatus, item);
            }
        }

        protected void RptProblems_ItemCommand(object source, RepeaterCommandEventArgs e)
        {
            ClearError();

            int problemId;
            if (e == null
                || !int.TryParse(Convert.ToString(e.CommandArgument, CultureInfo.InvariantCulture), NumberStyles.Integer, CultureInfo.InvariantCulture, out problemId)
                || problemId <= 0)
            {
                ShowError("Thao tác không hợp lệ.");
                RegisterAsyncTask(new PageAsyncTask(ct => LoadProblemsAsync(ct, preserveError: true)));
                return;
            }

            string commandName = e.CommandName ?? string.Empty;
            RegisterAsyncTask(new PageAsyncTask(ct => ExecuteStatusTransitionAsync(problemId, commandName, ct)));
        }

        protected static string GetStatusCssClass(ProblemStatus status)
        {
            switch (status)
            {
                case ProblemStatus.Published:
                    return "badge-status--published";
                case ProblemStatus.Draft:
                    return "badge-status--draft";
                case ProblemStatus.Archived:
                    return "badge-status--archived";
                default:
                    return "badge-status--archived";
            }
        }

        protected static string GetStatusLabel(ProblemStatus status)
        {
            switch (status)
            {
                case ProblemStatus.Published:
                    return "Đã xuất bản";
                case ProblemStatus.Draft:
                    return "Bản nháp";
                case ProblemStatus.Archived:
                    return "Đã lưu trữ";
                default:
                    return status.ToString();
            }
        }

        private static void ConfigureTransitionButton(LinkButton button, AdminProblemListItemDto item)
        {
            if (item.Status == ProblemStatus.Draft)
            {
                button.Visible = true;
                button.ToolTip = "Xuất bản bài toán";
                if (item.SampleTestCount >= 1 && item.HiddenTestCount >= 1)
                {
                    SetConfirmAttributes(
                        button,
                        string.Format(
                            CultureInfo.InvariantCulture,
                            "Bạn có chắc chắn muốn xuất bản bài toán \"{0}\"? Sau khi xuất bản, người dùng có thể xem và nộp bài.",
                            item.Title),
                        "Xuất bản bài toán?",
                        "Xuất bản",
                        "send",
                        "primary");
                }
                else
                {
                    ClearConfirmAttributes(button);
                }

                return;
            }

            if (item.Status == ProblemStatus.Published)
            {
                button.Visible = true;
                button.ToolTip = "Lưu trữ bài toán";
                SetConfirmAttributes(
                    button,
                    string.Format(
                        CultureInfo.InvariantCulture,
                        "Lưu trữ là trạng thái cuối và không thể xuất bản lại. Bạn có chắc chắn muốn lưu trữ bài toán \"{0}\"?",
                        item.Title),
                    "Lưu trữ bài toán?",
                    "Lưu trữ",
                    "archive",
                    "danger");
                return;
            }

            button.Visible = false;
            ClearConfirmAttributes(button);
        }

        private static void SetConfirmAttributes(
            LinkButton button,
            string message,
            string title,
            string okText,
            string icon,
            string tone)
        {
            button.Attributes["data-adm-confirm"] = message;
            button.Attributes["data-adm-confirm-title"] = title;
            button.Attributes["data-adm-confirm-ok"] = okText;
            button.Attributes["data-adm-confirm-icon"] = icon;
            button.Attributes["data-adm-confirm-tone"] = tone;
        }

        private static void ClearConfirmAttributes(LinkButton button)
        {
            button.Attributes.Remove("data-adm-confirm");
            button.Attributes.Remove("data-adm-confirm-title");
            button.Attributes.Remove("data-adm-confirm-ok");
            button.Attributes.Remove("data-adm-confirm-icon");
            button.Attributes.Remove("data-adm-confirm-tone");
        }

        private async Task LoadProblemsAsync(CancellationToken cancellationToken, bool preserveError)
        {
            if (_queries == null)
            {
                throw new InvalidOperationException("IAdminProblemQueries dependency was not injected.");
            }

            Result<IReadOnlyList<AdminProblemListItemDto>> result =
                await _queries.GetProblemsAsync(cancellationToken);

            if (result.IsFailure)
            {
                if (result.Error.Type == ErrorType.Forbidden)
                {
                    throw new HttpException(404, "Page not found.");
                }

                ShowError(result.Error.Message);
                rptProblems.Visible = false;
                pnlNoProblems.Visible = false;
                return;
            }

            if (!preserveError)
            {
                ClearError();
            }

            BindProblems(result.Value);
        }

        private void BindProblems(IReadOnlyList<AdminProblemListItemDto> problems)
        {
            if (problems == null || problems.Count == 0)
            {
                rptProblems.Visible = false;
                pnlNoProblems.Visible = true;
                return;
            }

            pnlNoProblems.Visible = false;
            rptProblems.Visible = true;
            rptProblems.DataSource = problems;
            rptProblems.DataBind();
        }

        private async Task ExecuteStatusTransitionAsync(int problemId, string commandName, CancellationToken cancellationToken)
        {
            if (_service == null)
            {
                throw new InvalidOperationException("IAdminProblemService dependency was not injected.");
            }

            Result actionResult;
            string successMessage;

            switch (commandName)
            {
                case CommandPublishProblem:
                    actionResult = await _service.PublishAsync(problemId, cancellationToken);
                    successMessage = string.Format(CultureInfo.InvariantCulture, "Đã xuất bản bài toán #{0}.", problemId);
                    break;
                case CommandArchiveProblem:
                    actionResult = await _service.ArchiveAsync(problemId, cancellationToken);
                    successMessage = string.Format(CultureInfo.InvariantCulture, "Đã lưu trữ bài toán #{0}.", problemId);
                    break;
                default:
                    ShowError("Thao tác không hợp lệ.");
                    await LoadProblemsAsync(cancellationToken, preserveError: true);
                    return;
            }

            if (actionResult.IsFailure)
            {
                if (actionResult.Error.Type == ErrorType.Forbidden)
                {
                    throw new HttpException(404, "Page not found.");
                }

                ShowError(actionResult.Error.Message);
                await LoadProblemsAsync(cancellationToken, preserveError: true);
                return;
            }

            Flash.Set(Context, FlashType.Success, successMessage);
            Response.Redirect(ResolveUrl("~/Admin/Problems.aspx"), false);
            Context.ApplicationInstance.CompleteRequest();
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
