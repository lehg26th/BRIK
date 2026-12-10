using System;
using System.Globalization;
using System.Threading.Tasks;
using System.Web;
using BRIK.Application.Common;
using BRIK.Application.Submissions;
using BRIK.Common;
using BRIK.Domain.Enums;
using Newtonsoft.Json;

namespace BRIK.Submissions
{
    public sealed class Status : HttpTaskAsyncHandler
    {
        public override bool IsReusable
        {
            get { return false; }
        }

        public override async Task ProcessRequestAsync(HttpContext context)
        {
            if (context == null)
            {
                return;
            }

            context.Response.ContentType = "application/json; charset=utf-8";
            context.Response.Cache.SetCacheability(HttpCacheability.NoCache);
            context.Response.Cache.SetNoStore();

            if (!string.Equals(context.Request.HttpMethod, "GET", StringComparison.OrdinalIgnoreCase))
            {
                context.Response.StatusCode = 405;
                context.Response.Write("{\"error\":\"Method not allowed.\"}");
                return;
            }

            if (context.User == null || context.User.Identity == null || !context.User.Identity.IsAuthenticated)
            {
                context.Response.StatusCode = 401;
                context.Response.Write("{\"error\":\"Unauthorized.\"}");
                return;
            }

            int id;
            if (!int.TryParse(context.Request.QueryString["id"], NumberStyles.Integer, CultureInfo.InvariantCulture, out id) || id <= 0)
            {
                context.Response.StatusCode = 400;
                context.Response.Write("{\"error\":\"Invalid submission id.\"}");
                return;
            }

            SubmissionDetailQueries queries = DependencyConfig.Resolve<SubmissionDetailQueries>(context);
            if (queries == null)
            {
                context.Response.StatusCode = 500;
                context.Response.Write("{\"error\":\"Service unavailable.\"}");
                return;
            }

            Result<SubmissionDetailDto> result = await queries
                .GetByIdAsync(id, includeSourceCode: false, cancellationToken: context.Request.TimedOutToken);

            if (result.IsFailure)
            {
                context.Response.StatusCode = result.Error.Type == ErrorType.Forbidden ? 403 : 404;
                context.Response.Write("{\"error\":\"Submission not found.\"}");
                return;
            }

            SubmissionDetailDto s = result.Value;
            bool completed = s.Status == SubmissionStatus.Completed;
            string verdictState = SubmissionDisplay.GetVerdictState(s.Status, s.Verdict);
            string verdictTone = GetVerdictTone(s.Status, s.Verdict);
            string compileOutput = (completed
                && s.Verdict != Verdict.InternalError
                && !string.IsNullOrWhiteSpace(s.CompileOutput))
                ? s.CompileOutput.Trim()
                : null;

            var payload = new
            {
                id = s.Id,
                kind = s.Kind.ToString(),
                kindLabel = SubmissionDisplay.FormatKind(s.Kind),
                status = s.Status.ToString(),
                statusLabel = SubmissionDisplay.FormatStatus(s.Status),
                completed = completed,
                verdict = s.Verdict.HasValue ? s.Verdict.Value.ToString() : null,
                verdictLabel = SubmissionDisplay.FormatVerdict(s.Status, s.Verdict),
                verdictState = verdictState,
                verdictTone = verdictTone,
                passedTests = s.PassedTests,
                totalTests = s.TotalTests,
                runtimeMs = s.RuntimeMs,
                runtimeText = SubmissionDisplay.FormatRuntime(s.RuntimeMs),
                runtimeComparison = SubmissionDisplay.FormatRuntimeComparison(s.RuntimeComparison, s.Language),
                failedSampleOrder = s.FailedSampleOrder,
                compileOutput = compileOutput,
                detailUrl = VirtualPathUtility.ToAbsolute("~/Submissions/Detail.aspx?id=" + s.Id.ToString(CultureInfo.InvariantCulture))
            };

            context.Response.Write(JsonConvert.SerializeObject(payload));
        }

        private static string GetVerdictTone(SubmissionStatus status, Verdict? verdict)
        {
            if (status != SubmissionStatus.Completed || !verdict.HasValue)
            {
                return "pending";
            }

            switch (verdict.Value)
            {
                case Verdict.Accepted:
                    return "ac";
                case Verdict.TimeLimitExceeded:
                case Verdict.MemoryLimitExceeded:
                    return "warn";
                default:
                    return "fail";
            }
        }
    }
}
