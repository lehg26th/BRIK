using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using BRIK.Infrastructure.Judging.Sandbox;
using Xunit;

namespace BRIK.Tests.Infrastructure.Judging.Sandbox
{
    /// <summary>Skips (not fails) when the local judge toolchain is not installed.</summary>
    public sealed class PythonFactAttribute : FactAttribute
    {
        public const string PythonPath = @"C:\brik-judge\python\python.exe";

        public PythonFactAttribute()
        {
            if (!File.Exists(PythonPath))
            {
                Skip = PythonPath + " not found: run setup-local-judge.ps1 to enable Judge tests.";
            }
        }
    }

    /// <summary>Real process runs in DEMO MODE (current user, Job Object limits only).</summary>
    [Trait("Category", "Judge")]
    public sealed class ProcessRunnerJudgeTests : IDisposable
    {
        private const long Mb = 1024L * 1024;
        private readonly string _workDir;
        private readonly ProcessRunner _runner = new ProcessRunner(null);

        public ProcessRunnerJudgeTests()
        {
            _workDir = Path.Combine(Path.GetTempPath(), "brik-t17-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_workDir);
        }

        public void Dispose()
        {
            try { Directory.Delete(_workDir, true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        }

        private Task<ProcessResult> Py(string code, string stdin = "", int timeoutMs = 10000,
            int maxOut = 1024 * 1024, long memBytes = 512 * Mb, int procs = 1, CancellationToken ct = default(CancellationToken))
        {
            return _runner.RunAsync(PythonFactAttribute.PythonPath, new[] { "-c", code }, _workDir, stdin,
                timeoutMs, maxOut, new JobLimits(memBytes, procs, 60000), ct);
        }

        [PythonFact]
        public async Task Stdin_Sum_ReturnsSeven()
        {
            var r = await Py("print(sum(map(int,input().split())))", "3 4\n");
            Assert.Equal(0, r.ExitCode);
            Assert.Equal("7", r.Stdout.Trim());
            Assert.False(r.TimedOut);
            Assert.True(r.PeakMemoryBytes > 0);
        }

        [PythonFact]
        public async Task Unicode_RoundTripsThroughStdinAndStdout()
        {
            var r = await Py("import sys\nsys.stdout.write(sys.stdin.buffer.read().decode('utf-8'))", "caf\u00e9 \u6f22\u5b57");
            Assert.Equal(0, r.ExitCode);
            Assert.Equal("caf\u00e9 \u6f22\u5b57", r.Stdout);
        }

        [PythonFact]
        public async Task InfiniteLoop_TimesOut()
        {
            var r = await Py("while True: pass", timeoutMs: 1000);
            Assert.True(r.TimedOut);
            Assert.True(r.ElapsedMs < 3000, "elapsed " + r.ElapsedMs);
        }

        [PythonFact]
        public async Task MemoryHog_IsStoppedAtLimit_WithPeakNearLimit()
        {
            var r = await Py("a=[]\nwhile True: a.append(bytearray(1048576))", timeoutMs: 20000, memBytes: 128 * Mb);
            Assert.NotEqual(0, r.ExitCode);
            Assert.True(r.PeakMemoryBytes >= (long)(0.9 * 128 * Mb), "peak " + r.PeakMemoryBytes);
        }

        [PythonFact]
        public async Task SpawningChildProcess_IsBlockedByActiveProcessLimit()
        {
            var r = await Py("import subprocess,sys\nsys.exit(subprocess.run([sys.executable,'-c','print(1)']).returncode)", procs: 1);
            Assert.NotEqual(0, r.ExitCode);
        }

        [PythonFact]
        public async Task HugeOutput_IsTruncated_WithoutHanging()
        {
            var r = await Py("import sys\nsys.stdout.write('x'*(5*1024*1024))", maxOut: 1024 * 1024, timeoutMs: 15000);
            Assert.True(r.OutputTruncated);
            Assert.False(r.TimedOut);
            Assert.Equal(1024 * 1024, r.Stdout.Length);
        }

        [PythonFact]
        public async Task LargeStdin_NotRead_DoesNotDeadlock()
        {
            string big = new string('a', 500 * 1024);
            var r = await Py("pass", big, timeoutMs: 10000);
            Assert.Equal(0, r.ExitCode);
            Assert.False(r.TimedOut);
        }

        [PythonFact]
        public async Task UnhandledException_NonZeroExit_WithStderr()
        {
            var r = await Py("raise Exception('boom')");
            Assert.NotEqual(0, r.ExitCode);
            Assert.False(r.TimedOut);
            Assert.Contains("boom", r.Stderr);
        }

        [PythonFact]
        public async Task Cancellation_ThrowsAndLeavesNoOrphan()
        {
            // Unique marker in the command line so only our child is matched (python.exe is shared).
            string marker = "brik_orphan_" + Guid.NewGuid().ToString("N");
            var cts = new CancellationTokenSource();
            cts.CancelAfter(500);

            await Assert.ThrowsAnyAsync<OperationCanceledException>(
                () => Py("# " + marker + "\nwhile True: pass", timeoutMs: 30000, ct: cts.Token));

            await Task.Delay(500);
            Assert.Equal(0, CountProcessesWithCommandLine(marker));
        }

        private static int CountProcessesWithCommandLine(string marker)
        {
            int count = 0;
            foreach (var p in Process.GetProcessesByName("python"))
            {
                try
                {
                    using (var s = new System.Management.ManagementObjectSearcher(
                        "SELECT CommandLine FROM Win32_Process WHERE ProcessId=" + p.Id))
                    {
                        foreach (System.Management.ManagementBaseObject o in s.Get())
                        {
                            var cl = o["CommandLine"] as string;
                            if (cl != null && cl.Contains(marker)) count++;
                        }
                    }
                }
                catch (Exception) { }
            }

            return count;
        }
    }
}
