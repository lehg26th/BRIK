namespace BRIK.Application.Judging
{
    /// <summary>Outcome of running the compiled/interpreted program once on one input.</summary>
    public sealed class RunResult
    {
        public RunResult(bool timedOut, bool outOfMemory, int exitCode, string stdout, bool outputTruncated, int timeMs)
        {
            TimedOut = timedOut;
            OutOfMemory = outOfMemory;
            ExitCode = exitCode;
            Stdout = stdout ?? string.Empty;
            OutputTruncated = outputTruncated;
            TimeMs = timeMs;
        }

        /// <summary>Wall-clock limit (time limit + exec overhead) was hit and the process was killed.</summary>
        public bool TimedOut { get; private set; }

        /// <summary>Heuristic: non-zero exit with peak memory ≥ 90% of the limit (see SKILL.md "Hạn chế").</summary>
        public bool OutOfMemory { get; private set; }

        public int ExitCode { get; private set; }

        public string Stdout { get; private set; }

        /// <summary>Stdout exceeded the output limit and was cut.</summary>
        public bool OutputTruncated { get; private set; }

        /// <summary>Wall-clock time in milliseconds, including interpreter/runtime start-up.</summary>
        public int TimeMs { get; private set; }
    }
}
