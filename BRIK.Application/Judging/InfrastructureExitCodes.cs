using System.Globalization;

namespace BRIK.Application.Judging
{
    /// <summary>
    /// The single list of process exit codes (Windows NTSTATUS) that mean "the sandboxed process could not even
    /// start" — a judge/host problem (window station, missing DLL, ACL, wrong image), never the user's fault.
    /// Such an exit ends the judge as InternalError instead of RE (run) or CE (compile). See finding N1.
    /// <para>
    /// Deliberately NOT listed: 0xC0000005 (access violation), 0xC00000FD (stack overflow),
    /// 0xC0000094 (integer divide by zero), 0xC0000409 (fail-fast / stack buffer overrun): user code crashes.
    /// </para>
    /// </summary>
    public static class InfrastructureExitCodes
    {
        /// <summary>STATUS_ACCESS_DENIED: the runner account cannot read the executable or a DLL.</summary>
        public static readonly int AccessDenied = unchecked((int)0xC0000022);

        /// <summary>STATUS_INVALID_IMAGE_FORMAT: wrong-bitness or corrupt executable/DLL.</summary>
        public static readonly int InvalidImageFormat = unchecked((int)0xC000007B);

        /// <summary>STATUS_DLL_NOT_FOUND.</summary>
        public static readonly int DllNotFound = unchecked((int)0xC0000135);

        /// <summary>STATUS_ENTRYPOINT_NOT_FOUND.</summary>
        public static readonly int EntryPointNotFound = unchecked((int)0xC0000139);

        /// <summary>STATUS_DLL_INIT_FAILED: typically no access to the parent's window station/desktop.</summary>
        public static readonly int DllInitFailed = unchecked((int)0xC0000142);

        /// <summary>STATUS_MISSING_SYSTEMFILE.</summary>
        public static readonly int MissingSystemFile = unchecked((int)0xC0000143);

        /// <summary>True when <paramref name="exitCode"/> is a process start-up failure of the host, not of the user code.</summary>
        public static bool IsInfrastructureFailure(int exitCode)
        {
            return exitCode == AccessDenied
                || exitCode == InvalidImageFormat
                || exitCode == DllNotFound
                || exitCode == EntryPointNotFound
                || exitCode == DllInitFailed
                || exitCode == MissingSystemFile;
        }

        /// <summary>Exit code as NTSTATUS hex for logs, e.g. -1073741502 → "0xC0000142".</summary>
        public static string ToHex(int exitCode)
        {
            return "0x" + exitCode.ToString("X8", CultureInfo.InvariantCulture);
        }
    }
}
