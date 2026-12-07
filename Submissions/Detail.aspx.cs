using System;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using System.Web;
using System.Web.UI;
using BRIK.Application.Submissions;
using BRIK.Common;
using BRIK.Domain.Enums;

namespace BRIK.Submissions
{
    public partial class Detail : Page
    {
        private readonly SubmissionDetailQueries _queries;

        protected bool RuntimeEmpty { get; private set; }

        protected bool TestsEmpty { get; private set; }

        protected Detail()
        {
        }

        public Detail(SubmissionDetailQueries queries)
        {
            if (queries == null) throw new ArgumentNullException("queries");
            _queries = queries;
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                string from = Request.QueryString["from"];
                bool isAdmin = Context != null
                    && Context.User != null
                    && Context.User.Identity != null
                    && Context.User.Identity.IsAuthenticated
                    && Context.User.IsInRole(nameof(Role.Admin));
                bool fromAdmin = isAdmin && string.Equals(from, "admin", StringComparison.OrdinalIgnoreCase);
                bool fromProfile = !fromAdmin && string.Equals(from, "profile", StringComparison.OrdinalIgnoreCase);

                phBreadcrumbAdmin.Visible = fromAdmin;
                phBreadcrumbProfile.Visible = fromProfile;

                if (fromAdmin)
                {
                    lnkBreadcrumbHistory.HRef = ResolveUrl("~/Admin/Submissions.aspx");
                    litBreadcrumbHistory.Text = "Toàn bộ bài nộp";
                }
                else
                {
                    bool fromSubmissionsPage = string.Equals(from, "subs", StringComparison.OrdinalIgnoreCase);
                    lnkBreadcrumbHistory.HRef = fromSubmissionsPage
                        ? ResolveUrl("~/Submissions/")
                        : ResolveUrl("~/Account/Profile.aspx#submissions");
                    litBreadcrumbHistory.Text = "Lịch sử nộp bài";
                }

                RegisterAsyncTask(new PageAsyncTask(LoadSubmissionAsync));
            }
        }

        protected void RefreshTimer_Tick(object sender, EventArgs e)
        {
            RegisterAsyncTask(new PageAsyncTask(LoadSubmissionAsync));
        }

        private async Task LoadSubmissionAsync(CancellationToken cancellationToken)
        {
            // Source is bound only on first load (litSourceCode is outside the UpdatePanel); a future full postback must re-read it.
            bool isFirstLoad = !IsPostBack;
            var result = await _queries.GetByIdAsync(GetSubmissionId(), includeSourceCode: isFirstLoad, cancellationToken: cancellationToken);
            if (result.IsFailure)
            {
                throw new HttpException(404, "Submission not found.");
            }

            Bind(result.Value);
        }

        private int GetSubmissionId()
        {
            int id;
            return int.TryParse(Request.QueryString["id"], NumberStyles.Integer, CultureInfo.InvariantCulture, out id)
                ? id
                : 0;
        }

        private void Bind(SubmissionDetailDto submission)
        {
            bool completed = submission.Status == SubmissionStatus.Completed;
            tmrRefresh.Enabled = !completed;

            string state = SubmissionDisplay.GetVerdictState(submission.Status, submission.Verdict);
            divBanner.Attributes["class"] = "verdict-banner verdict-banner--" + state;

            litVerdictTitle.Text = FormatBannerTitle(submission);
            litVerdictSub.Text = FormatBannerSub(submission);

            string problemUrl = ResolveUrl("~/Problems/Detail.aspx?slug=" + Uri.EscapeDataString(submission.ProblemSlug ?? string.Empty));
            lnkProblem.HRef = problemUrl;
            lnkProblemMeta.HRef = problemUrl;

            litProblemTitle.Text = submission.ProblemTitle ?? ("#" + submission.ProblemId.ToString(CultureInfo.InvariantCulture));
            litUserName.Text = submission.UserName ?? string.Empty;
            BindLanguageIcon(submission.Language);
            RuntimeEmpty = !submission.RuntimeMs.HasValue;
            TestsEmpty = !completed;
            litRuntime.Text = SubmissionDisplay.FormatRuntime(submission.RuntimeMs);
            phRuntimeComparison.Visible = submission.RuntimeComparison != null;
            litRuntimeComparison.Text = SubmissionDisplay.FormatRuntimeComparison(submission.RuntimeComparison, submission.Language);
            litPassedTests.Text = SubmissionDisplay.FormatTests(submission.Status, submission.PassedTests, submission.TotalTests);
            litSubmittedAt.Text = SubmissionDisplay.FormatTimestamp(submission.CreatedAt, includeSeconds: true);

            string diagnostic = BuildDiagnosticText(submission, completed);
            pnlErrorOutput.Visible = !string.IsNullOrEmpty(diagnostic);
            litErrorOutput.Text = diagnostic;

            if (!IsPostBack)
            {
                litSourceCode.Text = submission.SourceCode ?? string.Empty;
            }
        }

        private void BindLanguageIcon(Language language)
        {
            string label = SubmissionDisplay.FormatLanguage(language);
            metaLanguage.Attributes["data-lang"] = label;
            metaLanguage.Attributes["title"] = label;
            metaLanguage.Attributes["aria-label"] = label;

            bool isPython = language == Language.Python;
            imgLangPython.Visible = isPython;
            langIconBadge.Visible = !isPython;

            if (!isPython)
            {
                string modifier = language == Language.Cpp ? "detail-lang-icon--cpp" : "detail-lang-icon--cs";
                langIconBadge.Attributes["class"] = "detail-lang-icon " + modifier;
            }
        }

        private static string FormatBannerTitle(SubmissionDetailDto submission)
        {
            if (submission.Status == SubmissionStatus.Pending)
            {
                return "Đang chờ chấm...";
            }

            if (submission.Status == SubmissionStatus.Running)
            {
                return "Đang chấm bài...";
            }

            if (submission.Verdict == Verdict.Accepted)
            {
                return "Accepted (Đã giải thành công)";
            }

            return SubmissionDisplay.FormatVerdict(submission.Status, submission.Verdict);
        }

        private static string FormatBannerSub(SubmissionDetailDto submission)
        {
            string prefix = string.Format(
                CultureInfo.InvariantCulture,
                "Bài nộp #{0} · {1} · ",
                submission.Id,
                SubmissionDisplay.FormatKind(submission.Kind));

            if (submission.Status != SubmissionStatus.Completed)
            {
                return prefix + "Bài nộp đang được đưa vào hàng đợi chấm điểm";
            }

            if (submission.Verdict == Verdict.Accepted)
            {
                return string.Format(
                    CultureInfo.InvariantCulture,
                    "{0}Vượt qua toàn bộ {1}/{2} bộ kiểm thử!",
                    prefix,
                    submission.PassedTests,
                    submission.TotalTests);
            }

            return string.Format(
                CultureInfo.InvariantCulture,
                "{0}Đạt {1}/{2} bộ kiểm thử",
                prefix,
                submission.PassedTests,
                submission.TotalTests);
        }

        private static string BuildDiagnosticText(SubmissionDetailDto submission, bool completed)
        {
            if (!completed)
            {
                return string.Empty;
            }

            string sampleNote = submission.FailedSampleOrder.HasValue
                ? string.Format(CultureInfo.InvariantCulture, "Thất bại tại test mẫu #{0}", submission.FailedSampleOrder.Value)
                : string.Empty;
            string compile = string.IsNullOrWhiteSpace(submission.CompileOutput)
                ? string.Empty
                : submission.CompileOutput.Trim();

            if (!string.IsNullOrEmpty(sampleNote) && !string.IsNullOrEmpty(compile))
            {
                return sampleNote + "\n\n" + compile;
            }

            return !string.IsNullOrEmpty(compile) ? compile : sampleNote;
        }
    }
}
