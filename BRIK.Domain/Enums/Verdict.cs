namespace BRIK.Domain.Enums
{
    /// <summary>Final judge result. InternalError = judge failure, not the user's fault.</summary>
    public enum Verdict
    {
        Accepted = 1,
        WrongAnswer = 2,
        TimeLimitExceeded = 3,
        MemoryLimitExceeded = 4,
        RuntimeError = 5,
        CompilationError = 6,
        InternalError = 7
    }
}
