namespace BRIK.Domain.Common
{
    /// <summary>
    /// Stable keys carried by <see cref="DomainException.Code"/>.
    /// Application maps them to Vietnamese messages; never show raw codes to users.
    /// </summary>
    public static class DomainErrorCodes
    {
        public const string General = "Domain.General";

        // Generic field rules (field name is appended to the message, not the code).
        public const string Required = "Field.Required";
        public const string TooLong = "Field.TooLong";
        public const string OutOfRange = "Field.OutOfRange";
        public const string InvalidValue = "Field.Invalid";

        // Slug
        public const string SlugInvalid = "Slug.Invalid";

        // User
        public const string EmailInvalid = "User.EmailInvalid";

        // Problem / TestCase
        public const string ProblemInvalidTransition = "Problem.InvalidTransition";
        public const string ProblemPublishRequiresTests = "Problem.PublishRequiresTests";
        public const string ProblemPublishedRequiresTests = "Problem.PublishedRequiresTests";
        public const string TestCaseOrderDuplicate = "TestCase.OrderDuplicate";
        public const string TestCaseNotFound = "TestCase.NotFound";
        public const string TagNotPersisted = "Problem.TagNotPersisted";

        // Submission
        public const string SubmissionInvalidTransition = "Submission.InvalidTransition";
        public const string SubmissionInvalidResult = "Submission.InvalidResult";

        // Comment
        public const string CommentReplyDepth = "Comment.ReplyDepth";
        public const string CommentDeleted = "Comment.Deleted";
        public const string CommentNotAuthor = "Comment.NotAuthor";
    }
}
