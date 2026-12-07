using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using BRIK.Infrastructure.Judging.Sandbox;
using Xunit;

namespace BRIK.Tests.Infrastructure.Judging.Sandbox
{
    /// <summary>T17-M1: the sandboxed child never inherits the worker's environment.</summary>
    public sealed class ProcessRunnerEnvironmentTests : IDisposable
    {
        private static readonly string[] Whitelist =
        {
            "SystemRoot", "windir", "SystemDrive", "NUMBER_OF_PROCESSORS", "PROCESSOR_ARCHITECTURE",
            "PATH", "TEMP", "TMP", "PYTHONIOENCODING", "PYTHONDONTWRITEBYTECODE", "PYTHONNOUSERSITE"
        };

        private readonly string _workDir = Path.Combine(Path.GetTempPath(), "brik-env-" + Guid.NewGuid().ToString("N"));
        private const string SecretName = "BRIK_SECRET_X";

        public ProcessRunnerEnvironmentTests() { Directory.CreateDirectory(_workDir); }

        public void Dispose()
        {
            Environment.SetEnvironmentVariable(SecretName, null);
            try { Directory.Delete(_workDir, true); } catch (Exception) { }
        }

        private StringDictionary Apply(string exe)
        {
            var env = new StringDictionary();
            env["BRIK_SECRET_X"] = "top-secret";
            env["ConnectionStrings"] = "Server=prod;Password=x";
            env["USERPROFILE"] = @"C:\Users\worker";
            env["APPDATA"] = @"C:\Users\worker\AppData\Roaming";
            env["PATH"] = @"C:\worker\bin;C:\worker\secret";
            env["TEMP"] = @"C:\Users\worker\Temp";
            ProcessRunner.ApplySandboxEnvironment(env, exe, _workDir);
            return env;
        }

        [Fact]
        public void ApplySandboxEnvironment_RemovesUnknownVariables()
        {
            var env = Apply(@"C:\brik-judge\python\python.exe");

            Assert.False(env.ContainsKey("BRIK_SECRET_X"));
            Assert.False(env.ContainsKey("ConnectionStrings"));
            Assert.False(env.ContainsKey("USERPROFILE"));
            Assert.False(env.ContainsKey("APPDATA"));
        }

        [Fact]
        public void ApplySandboxEnvironment_ContainsExactlyTheWhitelist()
        {
            var env = Apply(@"C:\brik-judge\python\python.exe");

            var keys = env.Keys.Cast<string>().OrderBy(k => k, StringComparer.OrdinalIgnoreCase).ToList();
            var expected = Whitelist.OrderBy(k => k, StringComparer.OrdinalIgnoreCase).ToList();
            Assert.Equal(expected, keys, StringComparer.OrdinalIgnoreCase);
        }

        [Fact]
        public void ApplySandboxEnvironment_Path_IsExeDirectoryPlusSystem32_NotWorkerPath()
        {
            var env = Apply(@"C:\brik-judge\mingw\bin\g++.exe");

            Assert.Equal(@"C:\brik-judge\mingw\bin;" + Environment.SystemDirectory, env["PATH"]);
            Assert.DoesNotContain("worker", env["PATH"]);
        }

        [Fact]
        public void ApplySandboxEnvironment_TempAndTmp_AreTheWorkDirectory()
        {
            var env = Apply(@"C:\brik-judge\python\python.exe");

            Assert.Equal(_workDir, env["TEMP"]);
            Assert.Equal(_workDir, env["TMP"]);
        }

        [Fact]
        public void ApplySandboxEnvironment_FixedPythonAndSystemValues()
        {
            var env = Apply(@"C:\brik-judge\python\python.exe");

            Assert.Equal("utf-8", env["PYTHONIOENCODING"]);
            Assert.Equal("1", env["PYTHONDONTWRITEBYTECODE"]);
            Assert.Equal("1", env["PYTHONNOUSERSITE"]);
            Assert.Equal(env["SystemRoot"], env["windir"]);
            Assert.Equal(Environment.ProcessorCount.ToString(), env["NUMBER_OF_PROCESSORS"]);
            Assert.False(string.IsNullOrEmpty(env["SystemRoot"]));
            Assert.False(string.IsNullOrEmpty(env["SystemDrive"]));
            Assert.False(string.IsNullOrEmpty(env["PROCESSOR_ARCHITECTURE"]));
        }

        [Fact]
        public void ApplySandboxEnvironment_NullEnv_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => ProcessRunner.ApplySandboxEnvironment(null, "a.exe", _workDir));
        }

        [Fact]
        public async Task RunAsync_RealChildProcess_DoesNotSeeWorkerVariables()
        {
            Environment.SetEnvironmentVariable(SecretName, "top-secret");
            var cmd = Path.Combine(Environment.SystemDirectory, "cmd.exe");

            var result = await new ProcessRunner(null).RunAsync(
                cmd, new[] { "/c", "set" }, _workDir, null, 10000, 64 * 1024,
                new JobLimits(512L * 1024 * 1024, 1, 10000), CancellationToken.None);

            Assert.Equal(0, result.ExitCode);
            Assert.DoesNotContain(SecretName, result.Stdout, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("top-secret", result.Stdout);
            Assert.DoesNotContain("USERPROFILE", result.Stdout, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("TEMP=" + _workDir, result.Stdout);
            Assert.False(result.OutputIncomplete);
        }
    }

    /// <summary>T17-M3: UI restrictions of the job.</summary>
    public sealed class JobObjectUiRestrictionsTests
    {
        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool QueryInformationJobObject(IntPtr job, int infoClass, out uint info, uint length, IntPtr returnLength);

        [Fact]
        public void UiRestrictions_HasAllEightFlags()
        {
            Assert.Equal(0xFFu, JobObject.UiRestrictions);
        }

        [Fact]
        public void UiRestrictions_CoversEachFlagBit0x01To0x80()
        {
            for (var bit = 0; bit < 8; bit++)
                Assert.True((JobObject.UiRestrictions & (1u << bit)) != 0, "missing UI limit flag 0x" + (1 << bit).ToString("X"));
        }

        [Fact]
        public void NewJob_HasUiRestrictionsAppliedInTheOs()
        {
            using (var job = new JobObject(new JobLimits(256L * 1024 * 1024, 1, 5000)))
            {
                var field = typeof(JobObject).GetField("_handle", BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.NotNull(field);
                var handle = (SafeJobHandle)field.GetValue(job);

                uint flags;
                var ok = QueryInformationJobObject(handle.DangerousGetHandle(),
                    NativeMethods.JobObjectBasicUIRestrictions, out flags, 4, IntPtr.Zero);

                Assert.True(ok, "QueryInformationJobObject(4) failed, Win32 error " + Marshal.GetLastWin32Error());
                Assert.Equal(0xFFu, flags);
            }
        }
    }

    /// <summary>T17-M4 data carrier. The drain timeout itself cannot be reproduced inside a Job (see report).</summary>
    public sealed class ProcessResultOutputIncompleteTests
    {
        [Fact]
        public void OutputIncomplete_DefaultsToFalse()
        {
            Assert.False(new ProcessResult(0, "x", "", false, false, 1L, 1).OutputIncomplete);
        }

        [Fact]
        public void OutputIncomplete_IsCarried()
        {
            Assert.True(new ProcessResult(0, "x", "", false, false, 1L, 1, true).OutputIncomplete);
        }

        [Fact]
        public void OutputDrainGraceMs_IsTwoSeconds()
        {
            Assert.Equal(2000, ProcessRunner.OutputDrainGraceMs);
        }

        [Fact]
        public async Task RunAsync_NormalProcess_OutputIsCompleteAndFast()
        {
            var cmd = Path.Combine(Environment.SystemDirectory, "cmd.exe");
            var work = Path.GetTempPath();

            var result = await new ProcessRunner(null).RunAsync(
                cmd, new[] { "/c", "echo", "hello" }, work, null, 10000, 1024,
                new JobLimits(256L * 1024 * 1024, 1, 5000), CancellationToken.None);

            Assert.False(result.OutputIncomplete);
            Assert.Contains("hello", result.Stdout);
            Assert.True(result.ElapsedMs < ProcessRunner.OutputDrainGraceMs);
        }
    }
}
