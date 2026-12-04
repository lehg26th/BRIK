using BRIK.Domain.Enums;

namespace BRIK.Application.Submissions
{
    public sealed class SubmissionRequest
    {
        public SubmissionRequest(int problemId, Language language, string sourceCode)
        {
            ProblemId = problemId;
            Language = language;
            SourceCode = sourceCode;
        }

        public int ProblemId { get; private set; }
        public Language Language { get; private set; }
        public string SourceCode { get; private set; }
    }
}
