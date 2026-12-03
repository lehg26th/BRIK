namespace BRIK.Infrastructure.Judging.Sandbox
{
    /// <summary>Outcome of one sandboxed process run.</summary>
    internal sealed class ProcessResult
    {
        public ProcessResult(
            int exitCode,
            string stdout,
            string stderr,
            bool timedOut,
            bool outputTruncated,
            long peakMemoryBytes,
            int elapsedMs)
        {
            ExitCode = exitCode;
            Stdout = stdout ?? string.Empty;
            Stderr = stderr ?? string.Empty;
            TimedOut = timedOut;
            OutputTruncated = outputTruncated;
            PeakMemoryBytes = peakMemoryBytes;
            ElapsedMs = elapsedMs;
        }

        public int ExitCode { get; private set; }

        public string Stdout { get; private set; }

        public string Stderr { get; private set; }

        /// <summary>Wall-clock timeout hit; the job was terminated.</summary>
        public bool TimedOut { get; private set; }

        /// <summary>Stdout exceeded maxOutputBytes and was cut.</summary>
        public bool OutputTruncated { get; private set; }

        /// <summary>Peak committed memory reported by the Job Object.</summary>
        public long PeakMemoryBytes { get; private set; }

        public int ElapsedMs { get; private set; }
    }
}
