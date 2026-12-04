namespace BRIK.Application.Submissions
{
    public static class SubmissionErrorCodes
    {
        public const string RequestRequired = "Submission.RequestRequired";
        public const string AuthenticationRequired = "Submission.AuthenticationRequired";
        public const string ProblemNotPublished = "Submission.ProblemNotPublished";
        public const string RateLimitExceeded = "Submission.RateLimitExceeded";
    }
}
