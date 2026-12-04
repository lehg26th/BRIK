using System;

namespace BRIK.Application.Judging
{
    /// <summary>
    /// Per-problem limits for running user code (time/memory of the problem, output cap of the judge).
    /// Immutable; invalid values are rejected at construction.
    /// </summary>
    public sealed class SandboxLimits
    {
        /// <summary>Hard ceiling for captured stdout so a single run can never exhaust the worker's memory.</summary>
        public const int MaxOutputBytesCeiling = 64 * 1024 * 1024;

        public SandboxLimits(int timeLimitMs, int memoryLimitMb, int maxOutputBytes)
        {
            if (timeLimitMs <= 0)
                throw new ArgumentOutOfRangeException("timeLimitMs", timeLimitMs, "Time limit must be greater than 0.");
            if (memoryLimitMb <= 0)
                throw new ArgumentOutOfRangeException("memoryLimitMb", memoryLimitMb, "Memory limit must be greater than 0.");
            if (maxOutputBytes <= 0 || maxOutputBytes > MaxOutputBytesCeiling)
                throw new ArgumentOutOfRangeException(
                    "maxOutputBytes", maxOutputBytes, "Output limit must be between 1 byte and 64 MiB.");

            TimeLimitMs = timeLimitMs;
            MemoryLimitMb = memoryLimitMb;
            MaxOutputBytes = maxOutputBytes;
        }

        public int TimeLimitMs { get; private set; }

        public int MemoryLimitMb { get; private set; }

        public int MaxOutputBytes { get; private set; }
    }
}
