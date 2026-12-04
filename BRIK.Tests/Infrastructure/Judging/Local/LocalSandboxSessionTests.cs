using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Judging;
using BRIK.Infrastructure.Judging;
using BRIK.Infrastructure.Judging.Profiles;
using BRIK.Infrastructure.Judging.Sandbox;
using Xunit;

namespace BRIK.Tests.Infrastructure.Judging.Local
{
    /// <summary>Skips when a junction cannot be created (no cmd/mklink on this machine).</summary>
    public sealed class JunctionFactAttribute : FactAttribute
    {
        public JunctionFactAttribute()
        {
            var probe = Path.Combine(Path.GetTempPath(), "brik-junc-probe-" + Guid.NewGuid().ToString("N"));
            var target = probe + "-t";
            try
            {
                Directory.CreateDirectory(target);
                if (!SessionTestHelper.TryCreateJunction(probe, target))
                    Skip = "Cannot create directory junctions (cmd /c mklink /J failed) on this machine.";
            }
            finally
            {
                try { if (Directory.Exists(probe)) Directory.Delete(probe, false); } catch (Exception) { }
                try { if (Directory.Exists(target)) Directory.Delete(target, true); } catch (Exception) { }
            }
        }
    }

    internal static class SessionTestHelper
    {
        public static bool TryCreateJunction(string link, string target)
        {
            var psi = new ProcessStartInfo("cmd.exe", "/c mklink /J \"" + link + "\" \"" + target + "\"")
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            using (var p = Process.Start(psi))
            {
                p.StandardOutput.ReadToEnd();
                p.StandardError.ReadToEnd();
                p.WaitForExit();
                return p.ExitCode == 0 && Directory.Exists(link);
            }
        }
    }

    public sealed class SlotDirectoryTests : IDisposable
    {
        private readonly string _root = Path.Combine(Path.GetTempPath(), "brik-slotdir-" + Guid.NewGuid().ToString("N"));

        public SlotDirectoryTests() { Directory.CreateDirectory(_root); }

        public void Dispose()
        {
            try
            {
                foreach (var f in Directory.GetFiles(_root, "*", SearchOption.AllDirectories))
                    File.SetAttributes(f, FileAttributes.Normal);
                Directory.Delete(_root, true);
            }
            catch (Exception) { }
        }

        [Fact]
        public void Clean_RemovesFilesAndNestedDirectories_KeepsRoot()
        {
            var dir = Path.Combine(_root, "slot");
            Directory.CreateDirectory(Path.Combine(dir, "a", "b"));
            File.WriteAllText(Path.Combine(dir, "main.py"), "x");
            File.WriteAllText(Path.Combine(dir, "a", "b", "deep.txt"), "x");

            SlotDirectory.Clean(dir);

            Assert.True(Directory.Exists(dir));
            Assert.Empty(Directory.GetFileSystemEntries(dir));
        }

        [Fact]
        public void Clean_ReadOnlyFilesAndDirectories_AreRemoved()
        {
            var dir = Path.Combine(_root, "slot");
            var sub = Path.Combine(dir, "ro");
            Directory.CreateDirectory(sub);
            var file = Path.Combine(sub, "locked.txt");
            File.WriteAllText(file, "x");
            File.SetAttributes(file, FileAttributes.ReadOnly);
            File.SetAttributes(sub, FileAttributes.ReadOnly | FileAttributes.Directory);

            SlotDirectory.Clean(dir);

            Assert.Empty(Directory.GetFileSystemEntries(dir));
        }

        [Fact]
        public void Clean_EmptyDirectory_NoOp()
        {
            var dir = Path.Combine(_root, "empty");
            Directory.CreateDirectory(dir);
            SlotDirectory.Clean(dir);
            Assert.True(Directory.Exists(dir));
        }

        [Fact]
        public void Clean_BlankPath_Throws()
        {
            Assert.Throws<ArgumentException>(() => SlotDirectory.Clean(" "));
        }

        [JunctionFact]
        public void Clean_Junction_RemovesLinkButNotTarget()
        {
            var outside = Path.Combine(_root, "outside");
            Directory.CreateDirectory(outside);
            var precious = Path.Combine(outside, "precious.txt");
            File.WriteAllText(precious, "keep me");

            var dir = Path.Combine(_root, "slot");
            Directory.CreateDirectory(dir);
            Assert.True(SessionTestHelper.TryCreateJunction(Path.Combine(dir, "link"), outside));

            SlotDirectory.Clean(dir);

            Assert.Empty(Directory.GetFileSystemEntries(dir));
            Assert.True(Directory.Exists(outside));
            Assert.True(File.Exists(precious));
            Assert.Equal("keep me", File.ReadAllText(precious));
        }
    }

    public sealed class LocalSandboxSessionTests : IDisposable
    {
        private readonly string _slotDir = Path.Combine(Path.GetTempPath(), "brik-session-" + Guid.NewGuid().ToString("N"));
        private readonly SlotPool _pool = new SlotPool(2);
        private static readonly JudgeOptions Options = new JudgeOptions(@"C:\brik-judge", 2, 20000, 200);

        public LocalSandboxSessionTests() { Directory.CreateDirectory(_slotDir); }

        public void Dispose()
        {
            try { Directory.Delete(_slotDir, true); } catch (Exception) { }
        }

        private async Task<LocalSandboxSession> NewSessionAsync()
        {
            var slot = await _pool.RentAsync(CancellationToken.None);
            return new LocalSandboxSession(slot, _slotDir, new PythonProfile(), new SandboxLimits(1000, 64, 1024),
                new ProcessRunner(null), _pool, Options);
        }

        [Fact]
        public async Task Dispose_ReturnsSlotExactlyOnce_EvenWhenCalledTwice()
        {
            var s = await NewSessionAsync();
            Assert.Equal(1, _pool.AvailableCount);

            s.Dispose();
            s.Dispose();

            Assert.Equal(2, _pool.AvailableCount);
        }

        [Fact]
        public async Task Dispose_CleansSlotDirectory()
        {
            File.WriteAllText(Path.Combine(_slotDir, "main.py"), "print(1)");
            var s = await NewSessionAsync();
            s.Dispose();
            Assert.Empty(Directory.GetFileSystemEntries(_slotDir));
        }

        [Fact]
        public async Task UseAfterDispose_Throws()
        {
            var s = await NewSessionAsync();
            s.Dispose();
            await Assert.ThrowsAsync<ObjectDisposedException>(() => s.CompileAsync(CancellationToken.None));
            await Assert.ThrowsAsync<ObjectDisposedException>(() => s.RunAsync("", CancellationToken.None));
        }

        [Fact]
        public async Task RunAsync_BeforeCompile_ThrowsInvalidOperation()
        {
            var s = await NewSessionAsync();
            try
            {
                await Assert.ThrowsAsync<InvalidOperationException>(() => s.RunAsync("", CancellationToken.None));
            }
            finally { s.Dispose(); }
        }

        [Fact]
        public async Task CompileAsync_Python_ReturnsNotNeeded()
        {
            var s = await NewSessionAsync();
            try
            {
                Assert.Same(CompileResult.NotNeeded, await s.CompileAsync(CancellationToken.None));
            }
            finally { s.Dispose(); }
        }

        // ---- IsOutOfMemory decision table (limit 1000 => threshold 900) ----
        [Theory]
        [InlineData(true, 137, 1000, false)]   // timed out
        [InlineData(false, 0, 1000, false)]    // clean exit
        [InlineData(false, 1, 899, false)]     // below 90%
        [InlineData(false, 1, 900, true)]      // exactly 90%
        [InlineData(false, 1, 901, true)]      // above 90%
        [InlineData(false, 1, 5000, true)]
        public void IsOutOfMemory_DecisionTable(bool timedOut, int exit, long peak, bool expected)
        {
            Assert.Equal(expected, LocalSandboxSession.IsOutOfMemory(timedOut, exit, peak, 1000));
        }

        [Fact]
        public void IsOutOfMemory_NonPositiveLimit_False()
        {
            Assert.False(LocalSandboxSession.IsOutOfMemory(false, 1, 100, 0));
        }

        // ---- SanitizeCompilerMessage ----
        private const string SlotPath = @"C:\brik-judge\slots\0";
        private const string RootPath = @"C:\brik-judge";

        private static string Sanitize(string err, string outp = null, int max = 4096)
        {
            return LocalSandboxSession.SanitizeCompilerMessage(err, outp, SlotPath, RootPath, max);
        }

        [Fact]
        public void Sanitize_RemovesSlotPath_Backslash()
        {
            var m = Sanitize(@"C:\brik-judge\slots\0\main.cs(3,5): error CS1002: ; expected");
            Assert.Equal("main.cs(3,5): error CS1002: ; expected", m);
        }

        [Fact]
        public void Sanitize_RemovesSlotPath_ForwardSlash()
        {
            var m = Sanitize("C:/brik-judge/slots/0/main.cs(1,1): error CS0103");
            Assert.Equal("main.cs(1,1): error CS0103", m);
        }

        [Fact]
        public void Sanitize_IsCaseInsensitive()
        {
            var m = Sanitize(@"c:\BRIK-JUDGE\Slots\0\main.cs(1,1): error CS0103");
            Assert.Equal("main.cs(1,1): error CS0103", m);
        }

        [Fact]
        public void Sanitize_RemovesOtherJudgeRootPaths()
        {
            var m = Sanitize(@"error in C:\brik-judge\roslyn\csc.exe");
            Assert.DoesNotContain("brik-judge", m, StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public void Sanitize_CombinesStderrAndStdout()
        {
            var m = Sanitize("err line", "out line");
            Assert.Contains("err line", m);
            Assert.Contains("out line", m);
        }

        [Theory]
        [InlineData(null, null)]
        [InlineData("", "")]
        [InlineData("  \r\n ", "\n")]
        public void Sanitize_Empty_ReturnsNull(string err, string outp)
        {
            Assert.Null(Sanitize(err, outp));
        }

        [Fact]
        public void Sanitize_ExactlyMaxLength_NotTruncated()
        {
            var text = new string('a', 100);
            Assert.Equal(text, Sanitize(text, null, 100));
        }

        [Fact]
        public void Sanitize_TooLong_IsCutWithMarker_AtMostMaxLength()
        {
            var m = Sanitize(new string('a', 5000), null, 100);
            Assert.Equal(100, m.Length);
            Assert.EndsWith("... (truncated)", m);
        }

        [Fact]
        public void Sanitize_NonPositiveMax_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => Sanitize("x", null, 0));
        }
    }
}
