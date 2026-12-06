using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Web;
using System.Web.UI;
using System.Web.UI.HtmlControls;
using System.Web.UI.WebControls;
using BRIK.Application.Admin;
using BRIK.Application.Common;
using BRIK.Common;
using Newtonsoft.Json;

namespace BRIK.Admin
{
    /// <summary>
    /// Admin tag management page (/Admin/Tags.aspx, F-41, Q-28).
    /// Thin Web Forms page delegating tag queries, validation, uniqueness checks, and cascade deletes to Application services.
    /// </summary>
    public partial class Tags : Page
    {
        private const string CommandEditTag = "EditTag";
        private const int MaxDeletePreviewProblems = 3;

        private readonly IAdminTagQueries _queries;
        private readonly IAdminTagService _service;

        protected Tags()
        {
        }

        public Tags(IAdminTagQueries queries, IAdminTagService service)
        {
            if (queries == null) throw new ArgumentNullException("queries");
            if (service == null) throw new ArgumentNullException("service");

            _queries = queries;
            _service = service;
        }

        private int? EditingTagId
        {
            get { return ViewState["EditingTagId"] as int?; }
            set { ViewState["EditingTagId"] = value; }
        }

        private string EditingTagName
        {
            get { return ViewState["EditingTagName"] as string; }
            set { ViewState["EditingTagName"] = value; }
        }

        protected void Page_Init(object sender, EventArgs e)
        {
            Page.UnobtrusiveValidationMode = UnobtrusiveValidationMode.None;
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            SetBreadcrumb();
            if (!IsPostBack)
            {
                RegisterAsyncTask(new PageAsyncTask(ct => LoadTagsAsync(ct, preserveErrors: false)));
            }
        }

        protected void Page_PreRender(object sender, EventArgs e)
        {
            ValidationDisplay.DisableNativeValidation(Page);
        }

        protected void Page_PreRenderComplete(object sender, EventArgs e)
        {
            if (Response.IsRequestBeingRedirected)
            {
                return;
            }

            // Registered async tasks (BeginEditAsync, SaveTagAsync, DeleteTagAsync) run after PreRender
            // and before PreRenderComplete, so mode labels/icons and async field errors must be applied here.
            ValidationDisplay.HighlightInvalidInputs(Page);

            if (lblNameError.Visible)
            {
                MarkTagNameInvalid();
            }

            ApplyFormModeLabels();
        }

        protected void BtnSave_Click(object sender, EventArgs e)
        {
            ClearErrors();
            if (!Page.IsValid)
            {
                return;
            }

            RegisterAsyncTask(new PageAsyncTask(SaveTagAsync));
        }

        protected void BtnCancelEdit_Click(object sender, EventArgs e)
        {
            ClearErrors();
            ResetEditMode();
            RegisterAsyncTask(new PageAsyncTask(ct => LoadTagsAsync(ct, preserveErrors: false)));
        }

        protected void BtnConfirmDeleteTag_Click(object sender, EventArgs e)
        {
            ClearErrors();

            int tagId;
            if (!int.TryParse((hdnDeleteTagId.Value ?? string.Empty).Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out tagId)
                || tagId <= 0)
            {
                hdnDeleteTagId.Value = string.Empty;
                ShowError("Vui lòng chọn tag cần xóa.");
                RegisterAsyncTask(new PageAsyncTask(ct => LoadTagsAsync(ct, preserveErrors: true)));
                return;
            }

            hdnDeleteTagId.Value = string.Empty;
            RegisterAsyncTask(new PageAsyncTask(ct => DeleteTagAsync(tagId, ct)));
        }

        protected void RptTags_ItemDataBound(object sender, RepeaterItemEventArgs e)
        {
            if (e.Item.ItemType != ListItemType.Item && e.Item.ItemType != ListItemType.AlternatingItem)
            {
                return;
            }

            AdminTagListItemDto item = e.Item.DataItem as AdminTagListItemDto;
            if (item == null)
            {
                return;
            }

            HtmlButton btnOpenDeleteTag = e.Item.FindControl("btnOpenDeleteTag") as HtmlButton;
            if (btnOpenDeleteTag != null)
            {
                btnOpenDeleteTag.Attributes["data-adm-deletetag-open"] = "true";
                btnOpenDeleteTag.Attributes["data-tag-id"] = item.Id.ToString(CultureInfo.InvariantCulture);
                btnOpenDeleteTag.Attributes["data-tag-name"] = item.Name ?? string.Empty;
                btnOpenDeleteTag.Attributes["data-tag-problem-count"] = item.ProblemCount.ToString(CultureInfo.InvariantCulture);
                btnOpenDeleteTag.Attributes["data-tag-problems"] = SerializeProblemPreview(item.ProblemTitles);
            }
        }

        protected void RptTags_ItemCommand(object source, RepeaterCommandEventArgs e)
        {
            int tagId;
            if (e == null
                || !int.TryParse(Convert.ToString(e.CommandArgument, CultureInfo.InvariantCulture), NumberStyles.Integer, CultureInfo.InvariantCulture, out tagId)
                || tagId <= 0)
            {
                return;
            }

            ClearErrors();
            if (string.Equals(e.CommandName, CommandEditTag, StringComparison.OrdinalIgnoreCase))
            {
                RegisterAsyncTask(new PageAsyncTask(ct => BeginEditAsync(tagId, ct)));
            }
        }

        private async Task LoadTagsAsync(CancellationToken cancellationToken, bool preserveErrors)
        {
            if (_queries == null)
            {
                throw new InvalidOperationException("IAdminTagQueries dependency was not injected.");
            }

            Result<IReadOnlyList<AdminTagListItemDto>> result =
                await _queries.GetTagsAsync(cancellationToken);

            if (result.IsFailure)
            {
                ThrowIfForbidden(result.Error);
                ShowError(result.Error.Message);
                rptTags.Visible = false;
                pnlNoTags.Visible = false;
                return;
            }

            if (!preserveErrors)
            {
                ClearErrors();
            }

            BindTags(result.Value);
        }

        private async Task SaveTagAsync(CancellationToken cancellationToken)
        {
            if (_service == null)
            {
                throw new InvalidOperationException("IAdminTagService dependency was not injected.");
            }

            var request = new SaveAdminTagRequest(txtTagName.Text);
            int? editId = EditingTagId;

            Result result;
            if (editId.HasValue)
            {
                result = await _service.RenameAsync(editId.Value, request, cancellationToken);
            }
            else
            {
                Result<int> createResult = await _service.CreateAsync(request, cancellationToken);
                result = createResult.IsSuccess ? Result.Success() : Result.Failure(createResult.Error);
            }

            if (result.IsFailure)
            {
                if (editId.HasValue && result.Error.Type == ErrorType.NotFound)
                {
                    ResetEditMode();
                }

                HandleServiceFailure(result.Error);
                await LoadTagsAsync(cancellationToken, preserveErrors: true);
                return;
            }

            string savedName = (txtTagName.Text ?? string.Empty).Trim();
            string successMsg = editId.HasValue
                ? string.Format(CultureInfo.InvariantCulture, "Đã đổi tên tag thành \"{0}\".", savedName)
                : string.Format(CultureInfo.InvariantCulture, "Đã thêm tag \"{0}\".", savedName);
            Flash.Set(Context, FlashType.Success, successMsg);
            RedirectToSelf();
        }

        private async Task BeginEditAsync(int tagId, CancellationToken cancellationToken)
        {
            if (_queries == null)
            {
                throw new InvalidOperationException("IAdminTagQueries dependency was not injected.");
            }

            Result<IReadOnlyList<AdminTagListItemDto>> result =
                await _queries.GetTagsAsync(cancellationToken);
            if (result.IsFailure)
            {
                ThrowIfForbidden(result.Error);
                ShowError(result.Error.Message);
                return;
            }

            AdminTagListItemDto target = result.Value.FirstOrDefault(t => t.Id == tagId);
            if (target == null)
            {
                if (EditingTagId.HasValue && EditingTagId.Value == tagId)
                {
                    ResetEditMode();
                }

                ShowError("Không tìm thấy tag.");
                BindTags(result.Value);
                return;
            }

            EditingTagId = target.Id;
            EditingTagName = target.Name;
            txtTagName.Text = target.Name;
            BindTags(result.Value);
        }

        private async Task DeleteTagAsync(int tagId, CancellationToken cancellationToken)
        {
            if (_service == null)
            {
                throw new InvalidOperationException("IAdminTagService dependency was not injected.");
            }

            Result<string> deleteResult = await _service.DeleteAsync(tagId, cancellationToken);
            if (deleteResult.IsFailure)
            {
                if (deleteResult.Error.Type == ErrorType.NotFound && EditingTagId.HasValue && EditingTagId.Value == tagId)
                {
                    ResetEditMode();
                }

                HandleServiceFailure(deleteResult.Error);
                await LoadTagsAsync(cancellationToken, preserveErrors: true);
                return;
            }

            if (EditingTagId.HasValue && EditingTagId.Value == tagId)
            {
                ResetEditMode();
            }

            Flash.Set(
                Context,
                FlashType.Success,
                string.Format(CultureInfo.InvariantCulture, "Đã xóa tag \"{0}\".", deleteResult.Value));
            RedirectToSelf();
        }

        private static string SerializeProblemPreview(IReadOnlyList<string> titles)
        {
            if (titles == null || titles.Count == 0)
            {
                return "[]";
            }

            return JsonConvert.SerializeObject(titles.Take(MaxDeletePreviewProblems));
        }

        private void BindTags(IReadOnlyList<AdminTagListItemDto> tags)
        {
            bool hasTags = tags != null && tags.Count > 0;
            rptTags.Visible = hasTags;
            pnlNoTags.Visible = !hasTags;
            if (hasTags)
            {
                rptTags.DataSource = tags;
                rptTags.DataBind();
            }
        }

        private void HandleServiceFailure(Error error)
        {
            ThrowIfForbidden(error);

            if (error.Code == AdminTagErrorCodes.NameRequired
                || error.Code == AdminTagErrorCodes.NameTooLong
                || error.Code == AdminTagErrorCodes.NameDuplicate)
            {
                ShowFieldError(lblNameError, error.Message);
                return;
            }

            ShowError(error.Message);
        }

        private void ApplyFormModeLabels()
        {
            bool isEditing = EditingTagId.HasValue;
            btnCancelEdit.Visible = isEditing;
            icoSaveTag.Attributes["data-lucide"] = isEditing ? "save" : "plus";
            litSaveBtnText.Text = isEditing ? "Lưu cập nhật" : "Thêm Tag";
            litFormTitle.Text = isEditing && !string.IsNullOrEmpty(EditingTagName)
                ? string.Format(CultureInfo.InvariantCulture, "Đổi tên Tag: {0}", EditingTagName)
                : "Thêm Tag Mới";

            if (isEditing)
            {
                pnlTagFormPanel.CssClass = "adm-form-card is-editing";
                pnlTagFormPanel.Attributes["data-adm-editing"] = "true";
            }
            else
            {
                pnlTagFormPanel.CssClass = "adm-form-card";
                pnlTagFormPanel.Attributes.Remove("data-adm-editing");
            }
        }

        private void ResetEditMode()
        {
            EditingTagId = null;
            EditingTagName = null;
            txtTagName.Text = string.Empty;
        }

        private void ClearErrors()
        {
            pnlError.Visible = false;
            litError.Text = string.Empty;
            lblNameError.Visible = false;
            lblNameError.Text = string.Empty;
            txtTagName.CssClass = "adm-input";
            txtTagName.Attributes.Remove("aria-invalid");
        }

        private void MarkTagNameInvalid()
        {
            if (txtTagName.CssClass == null || txtTagName.CssClass.IndexOf(ValidationDisplay.InvalidCssClass, StringComparison.Ordinal) < 0)
            {
                txtTagName.CssClass = string.IsNullOrWhiteSpace(txtTagName.CssClass)
                    ? ValidationDisplay.InvalidCssClass
                    : txtTagName.CssClass + " " + ValidationDisplay.InvalidCssClass;
            }

            txtTagName.Attributes["aria-invalid"] = "true";
        }

        private static void ShowFieldError(Label label, string message)
        {
            label.Visible = true;
            label.Text = HttpUtility.HtmlEncode(message ?? string.Empty);
        }

        private void ShowError(string message)
        {
            pnlError.Visible = true;
            litError.Text = message ?? "Không thể xử lý yêu cầu.";
        }

        private void SetBreadcrumb()
        {
            AdminMaster adminMaster = Master as AdminMaster;
            if (adminMaster != null)
            {
                adminMaster.SetBreadcrumb("Tags", "Quản lý bài toán", "~/Admin/Problems.aspx");
            }
        }

        private void RedirectToSelf()
        {
            Response.Redirect(ResolveUrl("~/Admin/Tags.aspx"), false);
            Context.ApplicationInstance.CompleteRequest();
        }

        private static void ThrowIfForbidden(Error error)
        {
            if (error != null && error.Type == ErrorType.Forbidden)
            {
                throw new HttpException(404, "Page not found.");
            }
        }
    }
}
