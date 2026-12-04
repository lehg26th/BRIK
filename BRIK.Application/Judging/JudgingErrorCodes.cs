namespace BRIK.Application.Judging
{
    /// <summary>Stable <see cref="Common.Error.Code"/> values for judge program building.</summary>
    public static class JudgingErrorCodes
    {
        /// <summary>No judge driver exists for the language (C++ is planned for T35).</summary>
        public const string LanguageNotSupported = "Judge.LanguageNotSupported";
    }
}
