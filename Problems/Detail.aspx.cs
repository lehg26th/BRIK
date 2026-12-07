using System;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using System.Web;
using System.Web.Security;
using System.Web.UI;
using BRIK.Application.Abstractions;
using BRIK.Application.Comments;
using BRIK.Application.Problems;
using BRIK.Application.Submissions;
using BRIK.Domain.Enums;
using System.Web.UI.WebControls;

namespace BRIK.Problems
{
    /// <summary>
    /// Problem workspace /Problems/Detail.aspx?slug= (UC-05, F-13, F-14, F-20). Thin code-behind: reads the slug,
    /// asks <see cref="IProblemWorkspaceQueries"/> and binds the DTO; the statement Markdown
    /// is rendered to sanitized HTML by <see cref="IMarkdownRenderer"/>. Unknown, invalid or unpublished slugs → 404.
    /// </summary>
    public partial class Detail : Page
    {
        private readonly IProblemWorkspaceQueries _workspace;
        private readonly ISubmissionService _submissionService;
        private readonly IMarkdownRenderer _markdownRenderer;
        private readonly ICommentService _commentService;

        // Required by Visual Studio Web Forms Design View / IntelliSense;
        // ASP.NET runtime still generates only the public DI constructor below.
        protected Detail()
        {
        }

        public Detail(
            IProblemWorkspaceQueries workspace,
            ISubmissionService submissionService,
            IMarkdownRenderer markdownRenderer,
            ICommentService commentService)
        {
            if (workspace == null) throw new ArgumentNullException("workspace");
            if (submissionService == null) throw new ArgumentNullException("submissionService");
            if (markdownRenderer == null) throw new ArgumentNullException("markdownRenderer");
            if (commentService == null) throw new ArgumentNullException("commentService");
            _workspace = workspace;
            _submissionService = submissionService;
            _markdownRenderer = markdownRenderer;
            _commentService = commentService;
        }

        protected void Page_Init(object sender, EventArgs e)
        {
            var runButton = new Button
            {
                ID = "btnRunSubmission",
                Text = "Chạy thử",
                CssClass = "btn btn-sm btn-outline-secondary px-3"
            };
            runButton.Click += RunSubmission_Click;
            phSubmit.Controls.Add(runButton);

            var submitButton = new Button
            {
                ID = "btnSubmitSubmission",
                Text = "Nộp bài",
                CssClass = "btn btn-sm btn-primary px-3 fw-semibold"
            };
            submitButton.Click += SubmitSubmission_Click;
            phSubmit.Controls.Add(submitButton);

            phSubmit.Controls.Add(new Literal { ID = "litSubmissionMessage", Mode = LiteralMode.Encode });
            phSubmit.Controls.Add(new HyperLink
            {
                ID = "lnkSubmissionDetail",
                Text = "Xem chi tiết bài nộp",
                CssClass = "btn btn-sm btn-outline-primary ms-2",
                Visible = false
            });
        }

        private async void RunSubmission_Click(object sender, EventArgs e)
        {
            await CreatePendingSubmissionAsync(SubmissionKind.Run);
        }

        private async void SubmitSubmission_Click(object sender, EventArgs e)
        {
            await CreatePendingSubmissionAsync(SubmissionKind.Submit);
        }

        private async Task CreatePendingSubmissionAsync(SubmissionKind kind)
        {
            Literal message = phSubmit.FindControl("litSubmissionMessage") as Literal;
            HyperLink detailLink = phSubmit.FindControl("lnkSubmissionDetail") as HyperLink;
            if (_submissionService == null)
            {
                if (message != null) message.Text = "Chức năng nộp bài chưa được khởi tạo.";
                return;
            }

            var workspaceResult = await _workspace.GetBySlugAsync(Request.QueryString["slug"], CancellationToken.None);
            if (workspaceResult.IsFailure)
            {
                if (message != null) message.Text = workspaceResult.Error.Message;
                return;
            }

            var request = new SubmissionRequest(
                workspaceResult.Value.Detail.Id,
                ucEditor.SelectedLanguage,
                ucEditor.SourceCode);

            var result = kind == SubmissionKind.Run
                ? await _submissionService.RunAsync(request, CancellationToken.None)
                : await _submissionService.SubmitAsync(request, CancellationToken.None);

            if (message != null)
            {
                message.Text = result.IsSuccess
                    ? string.Format("Đã tạo submission #{0} ở trạng thái Pending.", result.Value.Id)
                    : result.Error.Message;
            }

            if (detailLink != null)
            {
                detailLink.Visible = result.IsSuccess;
                if (result.IsSuccess)
                {
                    detailLink.NavigateUrl = ResolveUrl(
                        "~/Submissions/Detail.aspx?id=" + result.Value.Id.ToString(CultureInfo.InvariantCulture));
                }
            }
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            RegisterAsyncTask(new PageAsyncTask(LoadWorkspaceAsync));
        }

        private async Task LoadWorkspaceAsync(CancellationToken cancellationToken)
        {
            var result = await _workspace.GetBySlugAsync(Request.QueryString["slug"], cancellationToken);
            if (result.IsFailure)
            {
                throw new HttpException(404, "Problem not found.");
            }

            Bind(result.Value);
            ucDiscussion.Initialize(_commentService, result.Value.Detail.Id);
            if (!IsPostBack)
            {
                await ucDiscussion.BindAsync(cancellationToken);
            }
        }

        private void Bind(ProblemWorkspaceDto workspace)
        {
            ProblemDetailDto problem = workspace.Detail;

            // HtmlTitle does not encode its text.
            Title = HttpUtility.HtmlEncode(problem.Title);
            litTitle.Text = problem.Title;
            litBreadcrumbTitle.Text = problem.Title;
            ucDifficulty.Difficulty = problem.Difficulty;
            litLimits.Text = string.Format(CultureInfo.InvariantCulture, "{0} ms / {1} MB", problem.TimeLimitMs, problem.MemoryLimitMb);
            // PassThrough literal: only ever receives the sanitized output of IMarkdownRenderer.
            litDescription.Text = _markdownRenderer.RenderToSafeHtml(problem.Description);

            rptTags.DataSource = problem.Tags;
            rptTags.DataBind();

            rptSamples.DataSource = problem.SampleTests;
            rptSamples.DataBind();
            phNoSamples.Visible = problem.SampleTests == null || problem.SampleTests.Count == 0;

            ucEditor.StarterCodes = workspace.StarterCodes;

            // Display only: T25 SubmissionService must still check sign-in and Published status on the server.
            phSubmit.Visible = workspace.CanSubmit;
            phSignIn.Visible = !workspace.IsAuthenticated;
            lnkSignIn.HRef = FormsAuthentication.LoginUrl + "?ReturnUrl=" + HttpUtility.UrlEncode(Request.RawUrl);
        }
    }
}
