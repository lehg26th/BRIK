using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using System.Web;
using System.Web.Security;
using System.Web.UI;
using System.Web.UI.HtmlControls;
using System.Web.UI.WebControls;
using BRIK.Application.Abstractions;
using BRIK.Application.Comments;
using BRIK.Application.Problems;
using BRIK.Application.Submissions;
using BRIK.Common;
using BRIK.Domain.Enums;
using BRIK.Security;

namespace BRIK.Problems
{
    /// <summary>
    /// Problem workspace /Problems/Detail.aspx?slug=. Thin code-behind: reads the slug,
    /// asks <see cref="IProblemWorkspaceQueries"/> and <see cref="IProblemQueries"/> and binds the DTOs;
    /// the statement Markdown is rendered to sanitized HTML by <see cref="IMarkdownRenderer"/>.
    /// Unknown, invalid or unpublished slugs → 404.
    /// </summary>
    public partial class Detail : Page
    {
        private const string RunQueuedMessage = "Đang chạy thử #{0} trên test mẫu.";
        private const string SubmitQueuedMessage = "Đã nộp bài #{0}, đang chấm trên toàn bộ test.";

        private readonly IProblemWorkspaceQueries _workspace;
        private readonly IProblemQueries _problemQueries;
        private readonly ISubmissionService _submissionService;
        private readonly IMarkdownRenderer _markdownRenderer;
        private readonly ICommentService _commentService;

        private string _currentSlug = string.Empty;

        // Required by Visual Studio Web Forms Design View / IntelliSense (1_Problems_Detail.aspx);
        // ASP.NET runtime still generates only the public DI constructor below.
        protected Detail()
        {
        }

        public Detail(
            IProblemWorkspaceQueries workspace,
            IProblemQueries problemQueries,
            ISubmissionService submissionService,
            IMarkdownRenderer markdownRenderer,
            ICommentService commentService)
        {
            if (workspace == null) throw new ArgumentNullException("workspace");
            if (problemQueries == null) throw new ArgumentNullException("problemQueries");
            if (submissionService == null) throw new ArgumentNullException("submissionService");
            if (markdownRenderer == null) throw new ArgumentNullException("markdownRenderer");
            if (commentService == null) throw new ArgumentNullException("commentService");

            _workspace = workspace;
            _problemQueries = problemQueries;
            _submissionService = submissionService;
            _markdownRenderer = markdownRenderer;
            _commentService = commentService;
        }

        protected void Page_Init(object sender, EventArgs e)
        {
            SiteMaster rootMaster = Master as SiteMaster;
            if (rootMaster != null)
            {
                rootMaster.UseWorkspaceLayout();
            }
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            BindHeaderUser();
            RegisterAsyncTask(new PageAsyncTask(LoadWorkspaceAsync));
        }

        protected void Page_PreRender(object sender, EventArgs e)
        {
            phResultIdle.Visible = !pnlSubmissionResult.Visible;
        }

        protected async void RunSubmission_Click(object sender, EventArgs e)
        {
            await CreatePendingSubmissionAsync(SubmissionKind.Run);
        }

        protected async void SubmitSubmission_Click(object sender, EventArgs e)
        {
            await CreatePendingSubmissionAsync(SubmissionKind.Submit);
        }

        protected bool IsCurrentProblem(string slug)
        {
            return !string.IsNullOrEmpty(_currentSlug)
                && string.Equals(_currentSlug, slug, StringComparison.OrdinalIgnoreCase);
        }

        protected string BuildDrawerSearchText(ProblemListItemDto item)
        {
            if (item == null)
            {
                return string.Empty;
            }

            string tags = item.Tags != null ? string.Join(" ", item.Tags) : string.Empty;
            return string.Format(
                CultureInfo.InvariantCulture,
                "{0} {1} {2} {3}",
                item.Id,
                item.Title ?? string.Empty,
                item.Slug ?? string.Empty,
                tags);
        }

        protected string GetDrawerStatusKey(ProblemListItemDto item)
        {
            if (item == null)
            {
                return "none";
            }

            if (item.IsSolved)
            {
                return "solved";
            }

            return item.IsAttempted ? "attempted" : "none";
        }

        protected string GetDrawerStatusIcon(ProblemListItemDto item)
        {
            if (item != null && item.IsSolved)
            {
                return "check-circle-2";
            }

            if (item != null && item.IsAttempted)
            {
                return "clock";
            }

            return "circle";
        }

        protected string GetDrawerDiffShort(Difficulty difficulty)
        {
            switch (difficulty)
            {
                case Difficulty.Easy:
                    return "Easy";
                case Difficulty.Medium:
                    return "Med.";
                case Difficulty.Hard:
                    return "Hard";
                default:
                    return difficulty.ToString();
            }
        }

        protected string GetDrawerDiffLabel(Difficulty difficulty)
        {
            switch (difficulty)
            {
                case Difficulty.Easy:
                    return "Dễ";
                case Difficulty.Medium:
                    return "Trung bình";
                case Difficulty.Hard:
                    return "Khó";
                default:
                    return difficulty.ToString();
            }
        }

        private void BindHeaderUser()
        {
            bool signedIn = Context != null
                && Context.User != null
                && Context.User.Identity != null
                && Context.User.Identity.IsAuthenticated;

            phWsGuest.Visible = !signedIn;
            phWsUser.Visible = signedIn;

            if (signedIn)
            {
                ucWsStreakBadge.Streak = StreakContext.Get(Context);
                ucWsUserMenu.UserName = Context.User.Identity.Name;
                ucWsUserMenu.IsAdmin = Context.User.IsInRole(nameof(Role.Admin));
            }
        }

        private async Task CreatePendingSubmissionAsync(SubmissionKind kind)
        {
            if (_submissionService == null)
            {
                ShowSubmissionFeedback("Chức năng nộp bài chưa được khởi tạo.", false, 0, kind);
                return;
            }

            var workspaceResult = await _workspace.GetBySlugAsync(Request.QueryString["slug"], CancellationToken.None);
            if (workspaceResult.IsFailure)
            {
                ShowSubmissionFeedback(workspaceResult.Error.Message, false, 0, kind);
                return;
            }

            var request = new SubmissionRequest(
                workspaceResult.Value.Detail.Id,
                ucEditor.SelectedLanguage,
                ucEditor.SourceCode);

            var result = kind == SubmissionKind.Run
                ? await _submissionService.RunAsync(request, CancellationToken.None)
                : await _submissionService.SubmitAsync(request, CancellationToken.None);

            if (result.IsSuccess)
            {
                ShowSubmissionFeedback(
                    string.Format(CultureInfo.InvariantCulture, kind == SubmissionKind.Run ? RunQueuedMessage : SubmitQueuedMessage, result.Value.Id),
                    true,
                    result.Value.Id,
                    kind);
            }
            else
            {
                ShowSubmissionFeedback(result.Error.Message, false, 0, kind);
            }
        }

        private void ShowSubmissionFeedback(string message, bool hasDetailLink, int submissionId, SubmissionKind kind)
        {
            pnlSubmissionResult.Visible = true;
            phResultIdle.Visible = false;
            litSubmissionMessage.Text = message ?? string.Empty;
            litResultMeta.Text = hasDetailLink
                ? string.Format(CultureInfo.InvariantCulture, "{0} #{1}", SubmissionDisplay.FormatKind(kind), submissionId)
                : SubmissionDisplay.FormatKind(kind);
            litResultBadge.Text = hasDetailLink ? "Đang chờ chấm" : "Không thể gửi";
            pnlSubmissionResult.CssClass = hasDetailLink
                ? "pd-result-card pd-result-card--pending"
                : "pd-result-card pd-result-card--fail pd-result-card--static-error";
            hfActiveRightTab.Value = "result";

            lnkSubmissionDetail.Visible = hasDetailLink;
            if (hasDetailLink)
            {
                lnkSubmissionDetail.NavigateUrl = ResolveUrl(
                    "~/Submissions/Detail.aspx?id=" + submissionId.ToString(CultureInfo.InvariantCulture));
                pnlSubmissionResult.Attributes["data-pd-submission-id"] = submissionId.ToString(CultureInfo.InvariantCulture);
                pnlSubmissionResult.Attributes["data-pd-submission-kind"] = kind.ToString();
                pnlSubmissionResult.Attributes["data-pd-status-url"] = ResolveUrl("~/Submissions/Status.ashx");
            }
            else
            {
                pnlSubmissionResult.Attributes.Remove("data-pd-submission-id");
                pnlSubmissionResult.Attributes.Remove("data-pd-submission-kind");
                pnlSubmissionResult.Attributes.Remove("data-pd-status-url");
            }
        }

        private async Task LoadWorkspaceAsync(CancellationToken cancellationToken)
        {
            var result = await _workspace.GetBySlugAsync(Request.QueryString["slug"], cancellationToken);
            if (result.IsFailure)
            {
                throw new HttpException(404, "Problem not found.");
            }

            List<ProblemListItemDto> allProblems = await LoadAllPublishedAsync(cancellationToken);

            Bind(result.Value, allProblems);
            ucDiscussion.Initialize(_commentService, result.Value.Detail.Id, BuildProblemUrl(result.Value.Detail.Slug));
            if (!IsPostBack)
            {
                await ucDiscussion.BindAsync(cancellationToken);
            }
        }

        private async Task<List<ProblemListItemDto>> LoadAllPublishedAsync(CancellationToken cancellationToken)
        {
            var allItems = new List<ProblemListItemDto>();
            int skip = 0;
            int total;

            do
            {
                var page = await _problemQueries.SearchAsync(new ProblemFilter(), skip, ProblemQueries.MaxPageSize, cancellationToken);
                total = page.Total;
                if (page.Items.Count == 0)
                {
                    break;
                }

                allItems.AddRange(page.Items);
                skip += page.Items.Count;
            }
            while (skip < total);

            return allItems;
        }

        private void Bind(ProblemWorkspaceDto workspace, IReadOnlyList<ProblemListItemDto> allProblems)
        {
            ProblemDetailDto problem = workspace.Detail;
            _currentSlug = problem.Slug ?? string.Empty;

            // HtmlTitle does not encode its text.
            Title = HttpUtility.HtmlEncode(problem.Title);
            litTitle.Text = string.Format(CultureInfo.InvariantCulture, "{0}. {1}", problem.Id, problem.Title);
            litBreadcrumbTitle.Text = problem.Title;
            ucDifficulty.Difficulty = problem.Difficulty;
            litLimits.Text = string.Format(CultureInfo.InvariantCulture, "{0} ms / {1} MB", problem.TimeLimitMs, problem.MemoryLimitMb);
            litTimeLimit.Text = string.Format(CultureInfo.InvariantCulture, "{0} ms", problem.TimeLimitMs);
            litMemoryLimit.Text = string.Format(CultureInfo.InvariantCulture, "{0} MB", problem.MemoryLimitMb);

            // PassThrough literal: only ever receives the sanitized output of IMarkdownRenderer.
            litDescription.Text = _markdownRenderer.RenderToSafeHtml(problem.Description);

            rptTags.DataSource = problem.Tags;
            rptTags.DataBind();

            rptSamples.DataSource = problem.SampleTests;
            rptSamples.DataBind();
            phNoSamples.Visible = problem.SampleTests == null || problem.SampleTests.Count == 0;

            rptSampleCaseTabs.DataSource = problem.SampleTests;
            rptSampleCaseTabs.DataBind();
            rptSampleCasePanels.DataSource = problem.SampleTests;
            rptSampleCasePanels.DataBind();
            phNoCasesPanel.Visible = problem.SampleTests == null || problem.SampleTests.Count == 0;

            ucEditor.StarterCodes = workspace.StarterCodes;

            // Display only: SubmissionService still checks sign-in and Published status on the server.
            btnRunSubmission.Enabled = workspace.CanSubmit;
            btnSubmitSubmission.Enabled = workspace.CanSubmit;
            if (!workspace.IsAuthenticated)
            {
                btnRunSubmission.ToolTip = "Đăng nhập để chạy thử";
                btnSubmitSubmission.ToolTip = "Đăng nhập để nộp bài";
            }

            lnkWsHeaderLogin.HRef = FormsAuthentication.LoginUrl + "?ReturnUrl=" + HttpUtility.UrlEncode(Request.RawUrl);

            BindNavigationAndDrawer(allProblems, problem.Slug);
        }

        private void BindNavigationAndDrawer(IReadOnlyList<ProblemListItemDto> allProblems, string currentSlug)
        {
            int currentIndex = -1;
            for (int i = 0; i < allProblems.Count; i++)
            {
                if (string.Equals(allProblems[i].Slug, currentSlug, StringComparison.OrdinalIgnoreCase))
                {
                    currentIndex = i;
                    break;
                }
            }

            ProblemListItemDto prev = currentIndex > 0 ? allProblems[currentIndex - 1] : null;
            ProblemListItemDto next = (currentIndex >= 0 && currentIndex + 1 < allProblems.Count)
                ? allProblems[currentIndex + 1]
                : null;

            ConfigureStepAnchor(btnPrevProblem, prev, true);
            ConfigureStepAnchor(btnNextProblem, next, false);
            ConfigurePickOneAnchor(btnPickOneProblem, allProblems, currentSlug);

            ProblemListItemDto currentSummary = currentIndex >= 0 ? allProblems[currentIndex] : null;
            if (currentSummary != null)
            {
                phAcceptanceRate.Visible = true;
                litAcceptanceRate.Text = "Tỉ lệ AC: " + currentSummary.AcceptanceRate.ToString("0.#%", CultureInfo.CurrentCulture);
                phStatusSolved.Visible = currentSummary.IsSolved;
                phStatusAttempted.Visible = !currentSummary.IsSolved && currentSummary.IsAttempted;
            }
            else
            {
                phAcceptanceRate.Visible = false;
                phStatusSolved.Visible = false;
                phStatusAttempted.Visible = false;
            }

            rptDrawerProblems.DataSource = allProblems;
            rptDrawerProblems.DataBind();
            phDrawerEmpty.Visible = allProblems.Count == 0;
        }

        private void ConfigureStepAnchor(HtmlAnchor link, ProblemListItemDto target, bool isPrevious)
        {
            if (link == null)
            {
                return;
            }

            if (target == null || string.IsNullOrEmpty(target.Slug))
            {
                string emptyLabel = isPrevious ? "Không có bài trước" : "Không có bài tiếp theo";
                link.HRef = string.Empty;
                link.Attributes["class"] = "ws-nav__step is-disabled";
                link.Attributes["aria-disabled"] = "true";
                link.Attributes["role"] = "link";
                link.Attributes["title"] = emptyLabel;
                link.Attributes["aria-label"] = emptyLabel;
                return;
            }

            string prefix = isPrevious ? "Bài trước: " : "Bài tiếp: ";
            string label = prefix + target.Id.ToString(CultureInfo.InvariantCulture) + ". " + (target.Title ?? target.Slug);
            link.HRef = BuildProblemUrl(target.Slug);
            link.Attributes["class"] = "ws-nav__step";
            link.Attributes.Remove("aria-disabled");
            link.Attributes.Remove("role");
            link.Attributes["title"] = label;
            link.Attributes["aria-label"] = label;
        }

        private void ConfigurePickOneAnchor(HtmlAnchor link, IReadOnlyList<ProblemListItemDto> allProblems, string currentSlug)
        {
            if (link == null)
            {
                return;
            }

            if (allProblems == null || allProblems.Count == 0)
            {
                link.HRef = string.Empty;
                link.Attributes["class"] = "ws-nav__step ws-nav__pick is-disabled";
                link.Attributes["aria-disabled"] = "true";
                link.Attributes["role"] = "link";
                return;
            }

            string query = string.IsNullOrEmpty(currentSlug)
                ? "?pick=1"
                : "?pick=1&exclude=" + Uri.EscapeDataString(currentSlug);
            link.HRef = ResolveUrl("~/Problems/Default.aspx" + query);
            link.Attributes["class"] = "ws-nav__step ws-nav__pick";
            link.Attributes.Remove("aria-disabled");
            link.Attributes.Remove("role");
        }

        private string BuildProblemUrl(string slug)
        {
            return ResolveUrl("~/Problems/Detail.aspx?slug=" + Uri.EscapeDataString(slug ?? string.Empty));
        }
    }
}
