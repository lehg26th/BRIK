using System;

namespace BRIK.Infrastructure.Judging.Sandbox
{
    /// <summary>
    /// Immutable limits applied to a Windows Job Object.
    /// </summary>
    internal sealed class JobLimits
    {
        /// <param name="memoryBytes">Per-process committed memory limit (JOB_OBJECT_LIMIT_PROCESS_MEMORY).</param>
        /// <param name="activeProcesses">
        /// Max live processes in the job. Use 1 when running user code (blocks fork bombs and
        /// spawning cmd/powershell); the g++ compile step needs ~8 (cc1plus, as, ld).
        /// </param>
        /// <param name="cpuTimeMs">
        /// Per-process user-mode CPU time backstop. The primary limit is the wall-clock timeout in ProcessRunner.
        /// </param>
        public JobLimits(long memoryBytes, int activeProcesses, int cpuTimeMs)
        {
            if (memoryBytes <= 0)
            {
                throw new ArgumentOutOfRangeException("memoryBytes", "Memory limit must be greater than 0.");
            }

            if (activeProcesses <= 0)
            {
                throw new ArgumentOutOfRangeException("activeProcesses", "Active process limit must be greater than 0.");
            }

            if (cpuTimeMs <= 0)
            {
                throw new ArgumentOutOfRangeException("cpuTimeMs", "CPU time limit must be greater than 0.");
            }

            MemoryBytes = memoryBytes;
            ActiveProcesses = activeProcesses;
            CpuTimeMs = cpuTimeMs;
        }

        public long MemoryBytes { get; private set; }

        public int ActiveProcesses { get; private set; }

        public int CpuTimeMs { get; private set; }
    }
}
