using System;
using System.Collections.Specialized;
using System.Runtime.InteropServices;
using System.Security;
using System.Threading;
using System.Threading.Tasks;
using BRIK.Infrastructure.Judging.Sandbox;
using Xunit;

namespace BRIK.Tests.Infrastructure.Judging.Sandbox
{
    public sealed class CommandLineTests
    {
        [DllImport("shell32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern IntPtr CommandLineToArgvW(string lpCmdLine, out int pNumArgs);

        [DllImport("kernel32.dll")]
        private static extern IntPtr LocalFree(IntPtr hMem);

        private static string[] Parse(string commandLine)
        {
            // CommandLineToArgvW treats the first token as the program name.
            int count;
            IntPtr ptr = CommandLineToArgvW("prog " + commandLine, out count);
            Assert.NotEqual(IntPtr.Zero, ptr);
            try
            {
                var result = new string[count - 1];
                for (int i = 1; i < count; i++)
                {
                    result[i - 1] = Marshal.PtrToStringUni(Marshal.ReadIntPtr(ptr, i * IntPtr.Size));
                }

                return result;
            }
            finally
            {
                LocalFree(ptr);
            }
        }

        [Theory]
        [InlineData("", "\"\"")]
        [InlineData("a b", "\"a b\"")]
        [InlineData("abc", "abc")]
        [InlineData("C:\\x\\", "C:\\x\\")]
        [InlineData("a\\\"b", "\"a\\\\\\\"b\"")]
        [InlineData("C:\\dir x\\", "\"C:\\dir x\\\\\"")]
        public void Quote_KnownCases(string input, string expected)
        {
            Assert.Equal(expected, CommandLine.Quote(input));
        }

        [Fact]
        public void Quote_Null_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => CommandLine.Quote(null));
        }

        [Fact]
        public void Escape_Null_ReturnsEmpty()
        {
            Assert.Equal(string.Empty, CommandLine.Escape(null));
        }

        [Fact]
        public void Escape_JoinsWithSpaces()
        {
            Assert.Equal("a \"b c\" \"\"", CommandLine.Escape(new[] { "a", "b c", "" }));
        }

        [Fact]
        public void Escape_RoundTrip_MatchesCommandLineToArgvW()
        {
            var inputs = new[]
            {
                "", "a", "a b", "  lead", "trail  ", "tab\there", "quote\"inside", "\"", "\"\"",
                "back\\slash", "C:\\x\\", "C:\\dir x\\", "a\\\"b", "a\\\\\"b", "\\\\", "\\\\\\\"",
                "end with quote\"", "x\\\\ y\\", "-c", "print(\"hi\")", "a&b|c>d<e^f%g%", "unicodé 漢字",
                "--flag=\"v w\"", "\\\" \\\\\" \\"
            };

            string line = CommandLine.Escape(inputs);
            string[] parsed = Parse(line);

            Assert.Equal(inputs, parsed);
        }
    }

    public sealed class JobLimitsTests
    {
        [Fact]
        public void Ctor_Valid_SetsProperties()
        {
            var l = new JobLimits(1024, 2, 3000);
            Assert.Equal(1024L, l.MemoryBytes);
            Assert.Equal(2, l.ActiveProcesses);
            Assert.Equal(3000, l.CpuTimeMs);
        }

        [Theory]
        [InlineData(0L)]
        [InlineData(-1L)]
        public void Ctor_BadMemory_Throws(long mem)
        {
            var ex = Assert.Throws<ArgumentOutOfRangeException>(() => new JobLimits(mem, 1, 1));
            Assert.Equal("memoryBytes", ex.ParamName);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-5)]
        public void Ctor_BadProcesses_Throws(int n)
        {
            var ex = Assert.Throws<ArgumentOutOfRangeException>(() => new JobLimits(1, n, 1));
            Assert.Equal("activeProcesses", ex.ParamName);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-5)]
        public void Ctor_BadCpu_Throws(int n)
        {
            var ex = Assert.Throws<ArgumentOutOfRangeException>(() => new JobLimits(1, 1, n));
            Assert.Equal("cpuTimeMs", ex.ParamName);
        }
    }

    public sealed class ProcessResultTests
    {
        [Fact]
        public void Ctor_NullOutputs_BecomeEmpty()
        {
            var r = new ProcessResult(3, null, null, true, true, 99L, 12);
            Assert.Equal(string.Empty, r.Stdout);
            Assert.Equal(string.Empty, r.Stderr);
            Assert.Equal(3, r.ExitCode);
            Assert.True(r.TimedOut);
            Assert.True(r.OutputTruncated);
            Assert.Equal(99L, r.PeakMemoryBytes);
            Assert.Equal(12, r.ElapsedMs);
        }
    }

    public sealed class RunnerCredentialsTests
    {
        private static SecureString Secure(string s)
        {
            var x = new SecureString();
            foreach (char c in s) x.AppendChar(c);
            return x;
        }

        [Fact]
        public void FromAppSettings_Null_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => RunnerCredentials.FromAppSettings(null));
        }

        [Fact]
        public void FromAppSettings_Empty_ReturnsNull()
        {
            Assert.Null(RunnerCredentials.FromAppSettings(new NameValueCollection()));
        }

        [Theory]
        [InlineData(null, "pw")]
        [InlineData("", "pw")]
        [InlineData("   ", "pw")]
        [InlineData("brik-runner", null)]
        [InlineData("brik-runner", "")]
        public void FromAppSettings_MissingOrBlank_ReturnsNull(string user, string password)
        {
            var s = new NameValueCollection();
            if (user != null) s[RunnerCredentials.UserKey] = user;
            if (password != null) s[RunnerCredentials.PasswordKey] = password;
            Assert.Null(RunnerCredentials.FromAppSettings(s));
        }

        [Fact]
        public void FromAppSettings_Valid_ReturnsReadOnlyPassword_AndToStringHidesIt()
        {
            var s = new NameValueCollection();
            s["Judge:RunnerUser"] = " brik-runner ";
            s["Judge:RunnerPassword"] = "S3cret!Pw";

            var c = RunnerCredentials.FromAppSettings(s);

            Assert.NotNull(c);
            Assert.Equal("brik-runner", c.UserName);
            Assert.True(c.Password.IsReadOnly());
            Assert.Equal(9, c.Password.Length);
            Assert.DoesNotContain("S3cret", c.ToString());
            Assert.Contains("brik-runner", c.ToString());
        }

        [Fact]
        public void Ctor_BlankUser_Throws()
        {
            Assert.Throws<ArgumentException>(() => new RunnerCredentials(" ", Secure("x")));
        }

        [Fact]
        public void Ctor_NullPassword_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new RunnerCredentials("u", null));
        }
    }

    public sealed class ProcessRunnerValidationTests
    {
        private static readonly JobLimits Limits = new JobLimits(64L * 1024 * 1024, 1, 1000);

        private static Task Run(string exe = "x.exe", string dir = "C:\\", int timeout = 1000, int max = 1000,
            JobLimits limits = null, CancellationToken ct = default(CancellationToken), bool nullLimits = false)
        {
            return new ProcessRunner(null).RunAsync(exe, new string[0], dir, "", timeout, max,
                nullLimits ? null : (limits ?? Limits), ct);
        }

        [Fact]
        public void IsDemoMode_ReflectsCredentials()
        {
            Assert.True(new ProcessRunner(null).IsDemoMode);
            var c = new RunnerCredentials("u", new SecureString());
            Assert.False(new ProcessRunner(c).IsDemoMode);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("  ")]
        public async Task RunAsync_BlankExe_Throws(string exe)
        {
            await Assert.ThrowsAsync<ArgumentException>(() => Run(exe: exe));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("  ")]
        public async Task RunAsync_BlankWorkDir_Throws(string dir)
        {
            await Assert.ThrowsAsync<ArgumentException>(() => Run(dir: dir));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public async Task RunAsync_BadTimeout_Throws(int t)
        {
            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => Run(timeout: t));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public async Task RunAsync_BadMaxOutput_Throws(int m)
        {
            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => Run(max: m));
        }

        [Fact]
        public async Task RunAsync_NullLimits_Throws()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Run(nullLimits: true));
        }

        [Fact]
        public async Task RunAsync_AlreadyCanceled_ThrowsBeforeStart()
        {
            var cts = new CancellationTokenSource();
            cts.Cancel();
            // Executable does not exist: reaching Process.Start would throw Win32Exception instead.
            await Assert.ThrowsAnyAsync<OperationCanceledException>(
                () => Run(exe: "Z:\\does-not-exist.exe", ct: cts.Token));
        }
    }

    public sealed class JobObjectTests
    {
        private static JobLimits Limits()
        {
            return new JobLimits(64L * 1024 * 1024, 1, 1000);
        }

        [Fact]
        public void Ctor_Null_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new JobObject(null));
        }

        [Fact]
        public void Constants_AreExpected()
        {
            Assert.Equal(0x250Au, JobObject.LimitFlags);
            Assert.Equal(0xC0DEu, JobObject.TerminatedExitCode);
        }

        [Fact]
        public void NewJob_NotDisposed_AndTerminateEmptyJobSucceeds()
        {
            using (var job = new JobObject(Limits()))
            {
                Assert.False(job.IsDisposed);
                Assert.True(job.Terminate());
                Assert.Equal(0L, job.PeakProcessMemoryBytes);
            }
        }

        [Fact]
        public void Dispose_IsIdempotent_AndMemberCallsThrow()
        {
            var job = new JobObject(Limits());
            job.Dispose();
            job.Dispose();

            Assert.True(job.IsDisposed);
            Assert.Throws<ObjectDisposedException>(() => job.Terminate());
            Assert.Throws<ObjectDisposedException>(() => job.PeakProcessMemoryBytes);
            Assert.Throws<ObjectDisposedException>(() => job.Assign(System.Diagnostics.Process.GetCurrentProcess()));
        }

        [Fact]
        public void Assign_Null_Throws()
        {
            using (var job = new JobObject(Limits()))
            {
                Assert.Throws<ArgumentNullException>(() => job.Assign(null));
            }
        }
    }
}
