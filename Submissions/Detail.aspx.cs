using BRIK.Application.Submissions;
using BRIK.Domain.Enums;
using System;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using System.Web;
using System.Web.UI;

namespace BRIK.Submissions
{
    public partial class Detail : Page
    {
        private readonly SubmissionDetailQueries _queries;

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
                RegisterAsyncTask(new PageAsyncTask(LoadSubmissionAsync));
            }
        }

        protected void RefreshTimer_Tick(object sender, EventArgs e)
        {
            RegisterAsyncTask(new PageAsyncTask(LoadSubmissionAsync));
        }

        private async Task LoadSubmissionAsync(CancellationToken cancellationToken)
        {
            var result = await _queries.GetByIdAsync(GetSubmissionId(), cancellationToken);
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
            litId.Text = submission.Id.ToString(CultureInfo.InvariantCulture);
            litProblemId.Text = submission.ProblemId.ToString(CultureInfo.InvariantCulture);
            litKind.Text = FormatKind(submission.Kind);
            litKindFact.Text = FormatKind(submission.Kind);
            litLanguage.Text = submission.Language.ToString();
            litStatus.Text = FormatStatus(submission.Status);

            bool completed = submission.Status == SubmissionStatus.Completed;
            tmrRefresh.Enabled = !completed;
            pnlResult.Visible = true;
            submissionResultTitle.Attributes["class"] = "submission-detail__title " + GetStatusTitleClass(submission.Status, submission.Verdict);

            litVerdict.Text = completed ? FormatVerdict(submission.Verdict) : "Chưa có kết quả";
            litVerdictHeading.Text = completed ? FormatVerdict(submission.Verdict) : FormatStatus(submission.Status);
            litTests.Text = completed
                ? string.Format(
                    CultureInfo.InvariantCulture,
                    "{0}/{1}",
                    submission.PassedTests,
                    submission.TotalTests)
                : "—";
            litRuntime.Text = submission.RuntimeMs.HasValue
                ? submission.RuntimeMs.Value.ToString(CultureInfo.InvariantCulture) + " ms"
                : "—";
            pnlCompileOutput.Visible = completed && !string.IsNullOrWhiteSpace(submission.CompileOutput);
            litCompileOutput.Text = submission.CompileOutput ?? string.Empty;
            litSourceCode.Text = submission.SourceCode ?? string.Empty;
        }

        private static string GetStatusTitleClass(SubmissionStatus status, Verdict? verdict)
        {
            if (status != SubmissionStatus.Completed)
            {
                return status == SubmissionStatus.Running
                    ? "submission-detail__title--running"
                    : "submission-detail__title--pending";
            }

            return "submission-detail__title--accepted";
        }

        private static string FormatKind(SubmissionKind kind)
        {
            return kind == SubmissionKind.Submit ? "Nộp bài" : "Chạy thử";
        }

        private static string FormatStatus(SubmissionStatus status)
        {
            switch (status)
            {
                case SubmissionStatus.Pending:
                    return "Đang chờ chấm";
                case SubmissionStatus.Running:
                    return "Đang chấm";
                default:
                    return "Đã chấm";
            }
        }

        private static string FormatVerdict(Verdict? verdict)
        {
            if (!verdict.HasValue) return "Không có kết quả";

            switch (verdict.Value)
            {
                case Verdict.Accepted:
                    return "Accepted";
                case Verdict.WrongAnswer:
                    return "Wrong Answer";
                case Verdict.TimeLimitExceeded:
                    return "Time Limit Exceeded";
                case Verdict.MemoryLimitExceeded:
                    return "Memory Limit Exceeded";
                case Verdict.RuntimeError:
                    return "Runtime Error";
                case Verdict.CompilationError:
                    return "Compilation Error";
                default:
                    return "Internal Error";
            }
        }
    }
}
