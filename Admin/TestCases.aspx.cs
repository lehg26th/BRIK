using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;
using BRIK.Application.Admin;
using BRIK.Application.Common;
using BRIK.Application.Problems.Signatures;
using BRIK.Common;
using BRIK.Domain.Common;
using BRIK.Domain.Entities;
using BRIK.Domain.Enums;

namespace BRIK.Admin
{
    /// <summary>
    /// Admin test cases management page (/Admin/TestCases.aspx[?problemId=], F-19, UC-12).
    /// Thin Web Forms page delegating queries, BR-17/BR-18/BR-25 checks, and EF6 deletion to Application services.
    /// </summary>
    public partial class TestCases : Page
    {
        private readonly IAdminProblemQueries _problemQueries;
        private readonly IAdminTestCaseQueries _testCaseQueries;
        private readonly IAdminTestCaseService _testCaseService;
        private readonly FunctionSignatureParser _signatureParser;

        protected TestCases()
        {
        }

        public TestCases(
            IAdminProblemQueries problemQueries,
            IAdminTestCaseQueries testCaseQueries,
            IAdminTestCaseService testCaseService,
            FunctionSignatureParser signatureParser)
        {
            if (problemQueries == null) throw new ArgumentNullException("problemQueries");
            if (testCaseQueries == null) throw new ArgumentNullException("testCaseQueries");
            if (testCaseService == null) throw new ArgumentNullException("testCaseService");
            if (signatureParser == null) throw new ArgumentNullException("signatureParser");

            _problemQueries = problemQueries;
            _testCaseQueries = testCaseQueries;
            _testCaseService = testCaseService;
            _signatureParser = signatureParser;
        }

        private int CurrentProblemId
        {
            get { return ViewState["CurrentProblemId"] is int id ? id : 0; }
            set { ViewState["CurrentProblemId"] = value; }
        }

        private int? EditingTestCaseId
        {
            get { return ViewState["EditingTestCaseId"] as int?; }
            set { ViewState["EditingTestCaseId"] = value; }
        }

        private int? EditingTestCaseOrder
        {
            get { return ViewState["EditingTestCaseOrder"] as int?; }
            set { ViewState["EditingTestCaseOrder"] = value; }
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
                int? requestedProblemId = ParseRequestedProblemId();
                RegisterAsyncTask(new PageAsyncTask(ct => LoadPageAsync(requestedProblemId, ct)));
            }
        }

        protected void Page_PreRender(object sender, EventArgs e)
        {
            ValidationDisplay.DisableNativeValidation(Page);
            ValidationDisplay.HighlightInvalidInputs(Page);
            ApplyFormModeLabels();
        }

        protected void DdlProblems_SelectedIndexChanged(object sender, EventArgs e)
        {
            int selectedId;
            if (int.TryParse(ddlProblems.SelectedValue, NumberStyles.Integer, CultureInfo.InvariantCulture, out selectedId) && selectedId > 0)
            {
                RedirectToProblem(selectedId);
            }
        }

        protected void BtnSave_Click(object sender, EventArgs e)
        {
            ClearErrors();
            if (!Page.IsValid)
            {
                return;
            }

            RegisterAsyncTask(new PageAsyncTask(SaveTestCaseAsync));
        }

        protected void BtnCancelEdit_Click(object sender, EventArgs e)
        {
            ClearErrors();
            ResetEditMode();
            RegisterAsyncTask(new PageAsyncTask(ct => ReloadCurrentProblemAsync(resetNextOrder: true, cancellationToken: ct)));
        }

        protected void RptTestCases_ItemCommand(object source, RepeaterCommandEventArgs e)
        {
            int testCaseId;
            if (e == null || !int.TryParse(Convert.ToString(e.CommandArgument, CultureInfo.InvariantCulture), NumberStyles.Integer, CultureInfo.InvariantCulture, out testCaseId) || testCaseId <= 0)
            {
                return;
            }

            ClearErrors();
            if (string.Equals(e.CommandName, "EditTest", StringComparison.OrdinalIgnoreCase))
            {
                RegisterAsyncTask(new PageAsyncTask(ct => BeginEditAsync(testCaseId, ct)));
            }
            else if (string.Equals(e.CommandName, "ToggleHidden", StringComparison.OrdinalIgnoreCase))
            {
                RegisterAsyncTask(new PageAsyncTask(ct => ToggleHiddenAsync(testCaseId, ct)));
            }
            else if (string.Equals(e.CommandName, "DeleteTest", StringComparison.OrdinalIgnoreCase))
            {
                RegisterAsyncTask(new PageAsyncTask(ct => DeleteTestCaseAsync(testCaseId, ct)));
            }
        }

        private async Task LoadPageAsync(int? requestedProblemId, CancellationToken cancellationToken)
        {
            Result<IReadOnlyList<AdminProblemListItemDto>> problemsResult =
                await _problemQueries.GetProblemsAsync(cancellationToken);
            if (problemsResult.IsFailure)
            {
                ThrowIfAccessOrMissing(problemsResult.Error);
                ShowError(problemsResult.Error.Message);
                return;
            }

            IReadOnlyList<AdminProblemListItemDto> problems = problemsResult.Value;
            if (problems.Count == 0)
            {
                if (requestedProblemId.HasValue)
                {
                    throw new HttpException(404, "Page not found.");
                }

                pnlNoProblems.Visible = true;
                pnlWorkspace.Visible = false;
                return;
            }

            pnlNoProblems.Visible = false;
            pnlWorkspace.Visible = true;
            BindProblemDropdown(problems);

            int targetProblemId = requestedProblemId.HasValue ? requestedProblemId.Value : problems[0].Id;
            Result<AdminProblemTestCasesDto> tcResult =
                await _testCaseQueries.GetByProblemIdAsync(targetProblemId, cancellationToken);
            if (tcResult.IsFailure)
            {
                ThrowIfAccessOrMissing(tcResult.Error);
                ShowError(tcResult.Error.Message);
                return;
            }

            CurrentProblemId = targetProblemId;
            SelectDropdownProblem(targetProblemId);
            BindProblemTestCases(tcResult.Value, resetNextOrder: true);
        }

        private async Task ReloadCurrentProblemAsync(bool resetNextOrder, CancellationToken cancellationToken)
        {
            if (CurrentProblemId <= 0)
            {
                throw new HttpException(404, "Page not found.");
            }

            Result<AdminProblemTestCasesDto> tcResult =
                await _testCaseQueries.GetByProblemIdAsync(CurrentProblemId, cancellationToken);
            if (tcResult.IsFailure)
            {
                ThrowIfAccessOrMissing(tcResult.Error);
                ShowError(tcResult.Error.Message);
                return;
            }

            BindProblemTestCases(tcResult.Value, resetNextOrder);
        }

        private async Task SaveTestCaseAsync(CancellationToken cancellationToken)
        {
            int order;
            if (!int.TryParse((txtOrder.Text ?? string.Empty).Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out order) || order < TestCase.MinOrder)
            {
                ShowFieldError(lblOrderError, "Thứ tự test phải là số nguyên từ 1 trở lên.");
                await ReloadCurrentProblemAsync(resetNextOrder: false, cancellationToken: cancellationToken);
                return;
            }

            var request = new SaveAdminTestCaseRequest(order, txtInput.Text, txtExpectedOutput.Text, chkIsHidden.Checked);
            int? editId = EditingTestCaseId;
            Result result;
            if (editId.HasValue)
            {
                result = await _testCaseService.UpdateAsync(CurrentProblemId, editId.Value, request, cancellationToken);
            }
            else
            {
                Result<int> addResult = await _testCaseService.AddAsync(CurrentProblemId, request, cancellationToken);
                result = addResult.IsSuccess ? Result.Success() : Result.Failure(addResult.Error);
            }

            if (result.IsFailure)
            {
                HandleServiceFailure(result.Error);
                await ReloadCurrentProblemAsync(resetNextOrder: false, cancellationToken: cancellationToken);
                return;
            }

            string successMsg = editId.HasValue
                ? string.Format(CultureInfo.InvariantCulture, "Đã cập nhật test case #{0}.", order)
                : string.Format(CultureInfo.InvariantCulture, "Đã thêm test case #{0}.", order);
            Flash.Set(Context, FlashType.Success, successMsg);
            RedirectToProblem(CurrentProblemId);
        }

        private async Task BeginEditAsync(int testCaseId, CancellationToken cancellationToken)
        {
            Result<AdminProblemTestCasesDto> tcResult =
                await _testCaseQueries.GetByProblemIdAsync(CurrentProblemId, cancellationToken);
            if (tcResult.IsFailure)
            {
                ThrowIfAccessOrMissing(tcResult.Error);
                ShowError(tcResult.Error.Message);
                return;
            }

            AdminTestCaseItemDto target = tcResult.Value.TestCases.FirstOrDefault(t => t.Id == testCaseId);
            if (target == null)
            {
                throw new HttpException(404, "Page not found.");
            }

            EditingTestCaseId = target.Id;
            EditingTestCaseOrder = target.Order;
            txtOrder.Text = target.Order.ToString(CultureInfo.InvariantCulture);
            txtInput.Text = target.Input;
            txtExpectedOutput.Text = target.ExpectedOutput;
            chkIsHidden.Checked = target.IsHidden;
            BindProblemTestCases(tcResult.Value, resetNextOrder: false);
        }

        private async Task ToggleHiddenAsync(int testCaseId, CancellationToken cancellationToken)
        {
            Result<AdminProblemTestCasesDto> tcResult =
                await _testCaseQueries.GetByProblemIdAsync(CurrentProblemId, cancellationToken);
            if (tcResult.IsFailure)
            {
                ThrowIfAccessOrMissing(tcResult.Error);
                ShowError(tcResult.Error.Message);
                return;
            }

            AdminTestCaseItemDto target = tcResult.Value.TestCases.FirstOrDefault(t => t.Id == testCaseId);
            if (target == null)
            {
                throw new HttpException(404, "Page not found.");
            }

            bool nextHidden = !target.IsHidden;
            var request = new SaveAdminTestCaseRequest(target.Order, target.Input, target.ExpectedOutput, nextHidden);
            Result updateResult = await _testCaseService.UpdateAsync(CurrentProblemId, target.Id, request, cancellationToken);
            if (updateResult.IsFailure)
            {
                HandleServiceFailure(updateResult.Error);
                BindProblemTestCases(tcResult.Value, resetNextOrder: false);
                return;
            }

            string label = nextHidden ? "Test ẩn" : "Test mẫu";
            Flash.Set(Context, FlashType.Success, string.Format(CultureInfo.InvariantCulture, "Đã đổi test case #{0} sang {1}.", target.Order, label));
            RedirectToProblem(CurrentProblemId);
        }

        private async Task DeleteTestCaseAsync(int testCaseId, CancellationToken cancellationToken)
        {
            Result deleteResult = await _testCaseService.DeleteAsync(CurrentProblemId, testCaseId, cancellationToken);
            if (deleteResult.IsFailure)
            {
                HandleServiceFailure(deleteResult.Error);
                await ReloadCurrentProblemAsync(resetNextOrder: false, cancellationToken: cancellationToken);
                return;
            }

            if (EditingTestCaseId.HasValue && EditingTestCaseId.Value == testCaseId)
            {
                ResetEditMode();
            }

            Flash.Set(Context, FlashType.Success, "Đã xóa test case.");
            RedirectToProblem(CurrentProblemId);
        }

        private void BindProblemDropdown(IReadOnlyList<AdminProblemListItemDto> problems)
        {
            ddlProblems.Items.Clear();
            foreach (AdminProblemListItemDto problem in problems)
            {
                string text = string.Format(
                    CultureInfo.InvariantCulture,
                    "#{0}: {1}",
                    problem.Id,
                    problem.Title);
                ddlProblems.Items.Add(new ListItem(text, problem.Id.ToString(CultureInfo.InvariantCulture)));
            }
        }

        private void SelectDropdownProblem(int problemId)
        {
            string value = problemId.ToString(CultureInfo.InvariantCulture);
            if (ddlProblems.Items.FindByValue(value) != null)
            {
                ddlProblems.SelectedValue = value;
            }
        }

        private void BindProblemTestCases(AdminProblemTestCasesDto dto, bool resetNextOrder)
        {
            Page.Title = HttpUtility.HtmlEncode(string.Format(CultureInfo.InvariantCulture, "Test Cases: {0}", dto.ProblemTitle));
            lnkEditProblem.HRef = ResolveUrl("~/Admin/ProblemEdit.aspx?id=" + dto.ProblemId.ToString(CultureInfo.InvariantCulture));
            spnProblemStatus.Attributes["class"] = "badge-status " + FormatStatusCssClass(dto.ProblemStatus);
            litProblemStatus.Text = FormatStatusLabel(dto.ProblemStatus);
            litSampleCount.Text = dto.SampleCount.ToString(CultureInfo.InvariantCulture);
            litHiddenCount.Text = dto.HiddenCount.ToString(CultureInfo.InvariantCulture);
            pnlPublishWarning.Visible = dto.ProblemStatus == ProblemStatus.Draft && (dto.SampleCount < 1 || dto.HiddenCount < 1);
            BindSignatureHint(dto.FunctionSignature);

            bool hasTests = dto.TestCases != null && dto.TestCases.Count > 0;
            rptTestCases.Visible = hasTests;
            pnlNoTests.Visible = !hasTests;
            if (hasTests)
            {
                rptTestCases.DataSource = dto.TestCases;
                rptTestCases.DataBind();
            }

            if (resetNextOrder && !EditingTestCaseId.HasValue)
            {
                int nextOrder = hasTests ? dto.TestCases.Max(t => t.Order) + 1 : 1;
                txtOrder.Text = nextOrder.ToString(CultureInfo.InvariantCulture);
            }
        }

        private void BindSignatureHint(string rawSignature)
        {
            Result<FunctionSignature> parsed = _signatureParser.Parse(rawSignature);
            if (parsed.IsFailure)
            {
                litSignatureInputHint.Text = "Chữ ký hàm không hợp lệ";
                spnSignatureOutputHint.Visible = false;
                litSignatureOutputHint.Text = string.Empty;
                return;
            }

            FunctionSignature sig = parsed.Value;
            litSignatureInputHint.Text = string.Format(
                CultureInfo.InvariantCulture,
                "Input {0} dòng",
                sig.Parameters.Count);
            spnSignatureOutputHint.Visible = true;
            litSignatureOutputHint.Text = string.Format(
                CultureInfo.InvariantCulture,
                "Output {0}",
                SignatureTypeNames.ToName(sig.ReturnType));
        }

        private void HandleServiceFailure(Error error)
        {
            ThrowIfAccessOrMissing(error);

            if (error.Code == AdminTestCaseErrorCodes.OrderInvalid || error.Code == DomainErrorCodes.TestCaseOrderDuplicate)
            {
                ShowFieldError(lblOrderError, error.Message);
                return;
            }

            if (error.Code == AdminTestCaseErrorCodes.InputRequired || error.Code == SignatureErrorCodes.TestCaseInvalidInput)
            {
                ShowFieldError(lblInputError, error.Message);
                return;
            }

            if (error.Code == AdminTestCaseErrorCodes.ExpectedOutputRequired || error.Code == SignatureErrorCodes.TestCaseInvalidExpectedOutput)
            {
                ShowFieldError(lblExpectedError, error.Message);
                return;
            }

            ShowError(error.Message);
        }

        private void ApplyFormModeLabels()
        {
            bool isEditing = EditingTestCaseId.HasValue;
            btnCancelEdit.Visible = isEditing;
            icoSaveTest.Attributes["data-lucide"] = isEditing ? "save" : "plus";
            litSaveBtnText.Text = isEditing ? "Lưu cập nhật" : "Thêm Test Case";
            litFormTitle.Text = isEditing && EditingTestCaseOrder.HasValue
                ? string.Format(CultureInfo.InvariantCulture, "Chỉnh sửa Test Case #{0}", EditingTestCaseOrder.Value)
                : "Thêm Test Case Mới";
        }

        private void ResetEditMode()
        {
            EditingTestCaseId = null;
            EditingTestCaseOrder = null;
            txtInput.Text = string.Empty;
            txtExpectedOutput.Text = string.Empty;
            chkIsHidden.Checked = false;
        }

        private void ClearErrors()
        {
            pnlError.Visible = false;
            litError.Text = string.Empty;
            lblOrderError.Visible = false;
            lblOrderError.Text = string.Empty;
            lblInputError.Visible = false;
            lblInputError.Text = string.Empty;
            lblExpectedError.Visible = false;
            lblExpectedError.Text = string.Empty;
        }

        private void ShowFieldError(Label label, string message)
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
                adminMaster.SetBreadcrumb("Test cases", "Quản lý bài toán", "~/Admin/Problems.aspx");
            }
        }

        private int? ParseRequestedProblemId()
        {
            string raw = Request.QueryString["problemId"];
            if (raw == null)
            {
                return null;
            }

            int parsed;
            if (!int.TryParse(raw.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out parsed) || parsed <= 0)
            {
                throw new HttpException(404, "Page not found.");
            }

            return parsed;
        }

        private void RedirectToProblem(int problemId)
        {
            Response.Redirect(
                ResolveUrl("~/Admin/TestCases.aspx?problemId=" + problemId.ToString(CultureInfo.InvariantCulture)),
                false);
            Context.ApplicationInstance.CompleteRequest();
        }

        private static void ThrowIfAccessOrMissing(Error error)
        {
            if (error != null && (error.Type == ErrorType.Forbidden || error.Type == ErrorType.NotFound))
            {
                throw new HttpException(404, "Page not found.");
            }
        }

        private static string FormatStatusLabel(ProblemStatus status)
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

        private static string FormatStatusCssClass(ProblemStatus status)
        {
            switch (status)
            {
                case ProblemStatus.Published:
                    return "badge-status--published";
                case ProblemStatus.Draft:
                    return "badge-status--draft";
                default:
                    return "badge-status--archived";
            }
        }
    }
}
