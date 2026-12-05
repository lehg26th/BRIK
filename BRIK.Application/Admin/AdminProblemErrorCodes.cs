namespace BRIK.Application.Admin
{
    /// <summary>Stable error codes for Admin problem create/update use cases (F-17, UC-10, Q-31).</summary>
    public static class AdminProblemErrorCodes
    {
        public const string RequestRequired = "AdminProblem.RequestRequired";
        public const string TitleRequired = "AdminProblem.TitleRequired";
        public const string TitleTooLong = "AdminProblem.TitleTooLong";
        public const string DescriptionRequired = "AdminProblem.DescriptionRequired";
        public const string DifficultyInvalid = "AdminProblem.DifficultyInvalid";
        public const string SlugDuplicate = "AdminProblem.SlugDuplicate";
        public const string TimeLimitOutOfRange = "AdminProblem.TimeLimitOutOfRange";
        public const string MemoryLimitOutOfRange = "AdminProblem.MemoryLimitOutOfRange";
        public const string TagNotFound = "AdminProblem.TagNotFound";
        public const string SignatureIncompatibleWithTests = "AdminProblem.SignatureIncompatibleWithTests";
    }
}
