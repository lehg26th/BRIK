using System;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using System.Web;
using System.Web.Security;
using System.Web.UI;
using BRIK.Application.Problems;

namespace BRIK.Problems
{
    /// <summary>
    /// Problem workspace /Problems/Detail.aspx?slug= (UC-05, F-13, F-14, F-20). Thin code-behind: reads the slug,
    /// asks <see cref="IProblemWorkspaceQueries"/> and binds the DTO. Unknown, invalid or unpublished slugs → 404.
    /// </summary>
    public partial class Detail : Page
    {
        private readonly IProblemWorkspaceQueries _workspace;

        // Required by Visual Studio Web Forms Design View / IntelliSense;
        // ASP.NET runtime still generates only the public DI constructor below.
        protected Detail()
        {
        }

        public Detail(IProblemWorkspaceQueries workspace)
        {
            if (workspace == null) throw new ArgumentNullException("workspace");
            _workspace = workspace;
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
            litDescription.Text = problem.Description;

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
