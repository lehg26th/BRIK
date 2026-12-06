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
using BRIK.Domain.Entities;
using BRIK.Domain.Enums;

namespace BRIK.Admin
{
    /// <summary>
    /// Admin create/edit problem page (/Admin/ProblemEdit.aspx[?id=], F-17, UC-10).
    /// Thin Web Forms page delegating queries, persistence, and Q-31 signature checks to Application services.
    /// </summary>
    public partial class ProblemEdit : Page
    {
        private const string SlugRegexPattern = @"^[a-z0-9]+(-[a-z0-9]+)*$";

        private readonly IAdminProblemQueries _queries;
        private readonly IAdminProblemService _service;

        private string EditHeadingTitle
        {
            get { return (string)ViewState["EditHeadingTitle"]; }
            set { ViewState["EditHeadingTitle"] = value; }
        }

        protected ProblemEdit()
        {
        }

        public ProblemEdit(IAdminProblemQueries queries, IAdminProblemService service)
        {
            if (queries == null) throw new ArgumentNullException("queries");
            if (service == null) throw new ArgumentNullException("service");

            _queries = queries;
            _service = service;
        }

        protected void Page_Init(object sender, EventArgs e)
        {
            Page.UnobtrusiveValidationMode = UnobtrusiveValidationMode.None;
            revSlug.ValidationExpression = SlugRegexPattern;

            rvTimeLimit.MinimumValue = Problem.MinTimeLimitMs.ToString(CultureInfo.InvariantCulture);
            rvTimeLimit.MaximumValue = Problem.MaxTimeLimitMs.ToString(CultureInfo.InvariantCulture);
            rvTimeLimit.ErrorMessage = string.Format(
                CultureInfo.InvariantCulture,
                "Thời gian chạy phải là số nguyên từ {0} đến {1} ms.",
                Problem.MinTimeLimitMs,
                Problem.MaxTimeLimitMs);

            rvMemoryLimit.MinimumValue = Problem.MinMemoryLimitMb.ToString(CultureInfo.InvariantCulture);
            rvMemoryLimit.MaximumValue = Problem.MaxMemoryLimitMb.ToString(CultureInfo.InvariantCulture);
            rvMemoryLimit.ErrorMessage = string.Format(
                CultureInfo.InvariantCulture,
                "Bộ nhớ tối đa phải là số nguyên từ {0} đến {1} MB.",
                Problem.MinMemoryLimitMb,
                Problem.MaxMemoryLimitMb);
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            int? editId = ParseEditProblemId();
            ConfigurePageChrome(editId.HasValue);

            if (!IsPostBack)
            {
                RegisterAsyncTask(new PageAsyncTask(ct => LoadFormAsync(editId, ct)));
            }
        }

        protected void Page_PreRender(object sender, EventArgs e)
        {
            ValidationDisplay.DisableNativeValidation(Page);
            ValidationDisplay.HighlightInvalidInputs(Page);
        }

        protected void BtnSave_Click(object sender, EventArgs e)
        {
            pnlError.Visible = false;
            litError.Text = string.Empty;

            if (!Page.IsValid)
            {
                return;
            }

            int? editId = ParseEditProblemId();
            RegisterAsyncTask(new PageAsyncTask(ct => SaveProblemAsync(editId, ct)));
        }

        private void ConfigurePageChrome(bool isEdit)
        {
            AdminMaster adminMaster = Master as AdminMaster;
            if (isEdit)
            {
                string title = !string.IsNullOrEmpty(EditHeadingTitle)
                    ? EditHeadingTitle
                    : "Chỉnh sửa bài toán";
                Page.Title = HttpUtility.HtmlEncode(title);
                litFormTitle.Text = title;
                if (adminMaster != null)
                {
                    adminMaster.SetBreadcrumb("Chỉnh sửa bài toán", "Quản lý bài toán", "~/Admin/Problems.aspx");
                }
            }
            else
            {
                Page.Title = "Thêm bài toán mới";
                litFormTitle.Text = "Thêm bài toán mới";
                if (adminMaster != null)
                {
                    adminMaster.SetBreadcrumb("Thêm bài toán mới", "Quản lý bài toán", "~/Admin/Problems.aspx");
                }
            }
        }

        private async Task LoadFormAsync(int? editId, CancellationToken cancellationToken)
        {
            if (_queries == null)
            {
                throw new InvalidOperationException("IAdminProblemQueries dependency was not injected.");
            }

            Result<IReadOnlyList<AdminTagOptionDto>> tagsResult =
                await _queries.GetAvailableTagsAsync(cancellationToken);

            if (tagsResult.IsFailure)
            {
                if (tagsResult.Error.Type == ErrorType.Forbidden)
                {
                    throw new HttpException(404, "Page not found.");
                }

                ShowError(tagsResult.Error.Message);
                return;
            }

            BindAvailableTags(tagsResult.Value);

            if (!editId.HasValue)
            {
                phEditActions.Visible = false;
                txtTimeLimit.Text = Problem.DefaultTimeLimitMs.ToString(CultureInfo.InvariantCulture);
                txtMemoryLimit.Text = Problem.DefaultMemoryLimitMb.ToString(CultureInfo.InvariantCulture);
                return;
            }

            Result<AdminProblemEditDto> editResult =
                await _queries.GetForEditAsync(editId.Value, cancellationToken);

            if (editResult.IsFailure)
            {
                if (editResult.Error.Type == ErrorType.Forbidden || editResult.Error.Type == ErrorType.NotFound)
                {
                    throw new HttpException(404, "Page not found.");
                }

                ShowError(editResult.Error.Message);
                return;
            }

            AdminProblemEditDto problem = editResult.Value;
            string editHeading = string.Format(
                CultureInfo.InvariantCulture,
                "Chỉnh sửa: {0} #{1}",
                problem.Title,
                problem.Id);
            EditHeadingTitle = editHeading;
            Page.Title = HttpUtility.HtmlEncode(editHeading);
            litFormTitle.Text = editHeading;
            phEditActions.Visible = true;
            lnkTestCases.HRef = ResolveUrl("~/Admin/TestCases.aspx?problemId=" + problem.Id.ToString(CultureInfo.InvariantCulture));
            lnkPreviewProblem.HRef = ResolveUrl("~/Problems/Detail.aspx?slug=" + Uri.EscapeDataString(problem.Slug ?? string.Empty));

            txtTitle.Text = problem.Title;
            txtSlug.Text = problem.Slug;
            ddlDifficulty.SelectedValue = problem.Difficulty.ToString();
            txtTimeLimit.Text = problem.TimeLimitMs.ToString(CultureInfo.InvariantCulture);
            txtMemoryLimit.Text = problem.MemoryLimitMb.ToString(CultureInfo.InvariantCulture);
            txtDescription.Text = problem.Description;
            txtSignature.Text = problem.FunctionSignature;

            var selectedIds = new HashSet<int>(problem.SelectedTagIds);
            foreach (ListItem item in cblTags.Items)
            {
                int tagId;
                if (int.TryParse(item.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out tagId))
                {
                    item.Selected = selectedIds.Contains(tagId);
                }
            }
        }

        private async Task SaveProblemAsync(int? editId, CancellationToken cancellationToken)
        {
            if (_service == null)
            {
                throw new InvalidOperationException("IAdminProblemService dependency was not injected.");
            }

            Difficulty difficulty;
            if (!Enum.TryParse(ddlDifficulty.SelectedValue, out difficulty) || !Enum.IsDefined(typeof(Difficulty), difficulty))
            {
                ShowError("Độ khó không hợp lệ.");
                return;
            }

            int? timeLimitMs;
            if (!TryParseOptionalLimit(txtTimeLimit.Text, out timeLimitMs))
            {
                ShowError("Thời gian chạy phải là số nguyên hợp lệ.");
                return;
            }

            int? memoryLimitMb;
            if (!TryParseOptionalLimit(txtMemoryLimit.Text, out memoryLimitMb))
            {
                ShowError("Bộ nhớ tối đa phải là số nguyên hợp lệ.");
                return;
            }

            var request = new SaveAdminProblemRequest(
                txtTitle.Text,
                txtSlug.Text,
                txtDescription.Text,
                difficulty,
                txtSignature.Text,
                timeLimitMs,
                memoryLimitMb,
                ReadSelectedTagIds());

            if (!editId.HasValue)
            {
                Result<int> createResult = await _service.CreateAsync(request, cancellationToken);
                if (createResult.IsFailure)
                {
                    HandleSaveFailure(createResult.Error);
                    return;
                }
            }
            else
            {
                Result updateResult = await _service.UpdateAsync(editId.Value, request, cancellationToken);
                if (updateResult.IsFailure)
                {
                    HandleSaveFailure(updateResult.Error);
                    return;
                }
            }

            Flash.Set(Context, FlashType.Success, "Đã lưu bài toán.");
            Response.Redirect(ResolveUrl("~/Admin/Problems.aspx"), false);
            Context.ApplicationInstance.CompleteRequest();
        }

        private void HandleSaveFailure(Error error)
        {
            if (error.Type == ErrorType.Forbidden || error.Type == ErrorType.NotFound)
            {
                throw new HttpException(404, "Page not found.");
            }

            ShowError(error.Message);
        }

        private void BindAvailableTags(IReadOnlyList<AdminTagOptionDto> tags)
        {
            bool hasTags = tags != null && tags.Count > 0;
            phTags.Visible = hasTags;
            pnlNoTags.Visible = !hasTags;

            if (!hasTags)
            {
                cblTags.Items.Clear();
                return;
            }

            cblTags.Items.Clear();
            foreach (AdminTagOptionDto tag in tags)
            {
                cblTags.Items.Add(new ListItem(
                    HttpUtility.HtmlEncode(tag.Name),
                    tag.Id.ToString(CultureInfo.InvariantCulture)));
            }
        }

        private IReadOnlyList<int> ReadSelectedTagIds()
        {
            var tagIds = new List<int>();
            foreach (ListItem item in cblTags.Items)
            {
                int tagId;
                if (item.Selected && int.TryParse(item.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out tagId))
                {
                    tagIds.Add(tagId);
                }
            }
            return tagIds;
        }

        private int? ParseEditProblemId()
        {
            string rawId = Request.QueryString["id"];
            if (rawId == null)
            {
                return null;
            }

            int parsedId;
            if (!int.TryParse(rawId.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out parsedId) || parsedId <= 0)
            {
                throw new HttpException(404, "Page not found.");
            }

            return parsedId;
        }

        private static bool TryParseOptionalLimit(string raw, out int? value)
        {
            if (string.IsNullOrWhiteSpace(raw))
            {
                value = null;
                return true;
            }

            int parsed;
            if (!int.TryParse(raw.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out parsed))
            {
                value = null;
                return false;
            }

            value = parsed;
            return true;
        }

        private void ShowError(string message)
        {
            pnlError.Visible = true;
            litError.Text = message ?? "Không thể lưu bài toán.";
        }
    }
}
