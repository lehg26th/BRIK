namespace BRIK.Application.Judging
{
    /// <summary>Outcome of the compile step of a sandbox session.</summary>
    public sealed class CompileResult
    {
        /// <summary>Interpreted languages (Python) have no compile step.</summary>
        public static readonly CompileResult NotNeeded = new CompileResult(true, null);

        public CompileResult(bool success, string message)
        {
            Success = success;
            Message = message;
        }

        public bool Success { get; private set; }

        /// <summary>
        /// Compiler output, already stripped of internal paths and truncated (≤ 4096 chars).
        /// Untrusted text: must be HTML-encoded when displayed.
        /// </summary>
        public string Message { get; private set; }
    }
}
