using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Configuration;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Judging;
using BRIK.Domain.Enums;
using BRIK.Infrastructure.Judging;
using BRIK.Infrastructure.Judging.Profiles;
using BRIK.Infrastructure.Judging.Sandbox;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace BRIK.Tests.Infrastructure.Judging.Local
{
    internal sealed class CapturingTraceListener : TraceListener
    {
        private readonly object _gate = new object();
        private readonly List<string> _messages = new List<string>();

        public override void Write(string message) { Add(message); }
        public override void WriteLine(string message) { Add(message); }

        public override void TraceEvent(TraceEventCache eventCache, string source, TraceEventType eventType, int id, string message)
        {
            Add(message);
        }

        public override void TraceEvent(TraceEventCache eventCache, string source, TraceEventType eventType, int id, string format, params object[] args)
        {
            Add(args == null || args.Length == 0 ? format : string.Format(format, args));
        }

        private void Add(string m) { lock (_gate) { _messages.Add(m ?? string.Empty); } }

        public bool Contains(string text)
        {
            lock (_gate) { return _messages.Any(m => m.Contains(text)); }
        }
    }

    public sealed class AddJudgingFailClosedTests
    {
        private static NameValueCollection S(params string[] kv)
        {
            var c = new NameValueCollection();
            for (var i = 0; i < kv.Length; i += 2) c[kv[i]] = kv[i + 1];
            return c;
        }

        [Theory]
        [InlineData(null, null)]
        [InlineData("brik-runner", null)]
        [InlineData(null, "SuperSecret123")]
        [InlineData("brik-runner", "")]
        [InlineData("  ", "SuperSecret123")]
        public void AddJudging_MissingCredentials_ThrowsWithoutLeakingPassword(string user, string password)
        {
            var settings = S("Judge:RunnerUser", user, "Judge:RunnerPassword", password);

            var ex = Assert.Throws<ConfigurationErrorsException>(() => new ServiceCollection().AddJudging(settings));

            Assert.Contains(JudgingServiceCollectionExtensions.MissingCredentialsMessage, ex.Message);
            Assert.DoesNotContain("SuperSecret123", ex.Message);
        }

        [Fact]
        public void AddJudging_NoCredentials_NoFlag_Throws()
        {
            Assert.Throws<ConfigurationErrorsException>(() => new ServiceCollection().AddJudging(new NameValueCollection()));
        }

        [Fact]
        public void AddJudging_NoCredentials_FlagFalse_Throws()
        {
            Assert.Throws<ConfigurationErrorsException>(
                () => new ServiceCollection().AddJudging(S("Judge:AllowDemoMode", "false")));
        }

        [Theory]
        [InlineData("true")]
        [InlineData("TRUE")]
        [InlineData("  True ")]
        public void AddJudging_NoCredentials_FlagTrue_RegistersRunner_AndWarns(string flag)
        {
            var listener = new CapturingTraceListener();
            Trace.Listeners.Add(listener);
            try
            {
                var services = new ServiceCollection().AddJudging(S("Judge:AllowDemoMode", flag));

                Assert.IsType<LocalProcessCodeRunner>(services.BuildServiceProvider().GetRequiredService<ICodeRunner>());
                Assert.True(listener.Contains("DEMO MODE"));
            }
            finally { Trace.Listeners.Remove(listener); }
        }

        [Fact]
        public void AddJudging_WithCredentials_IgnoresFlag_EvenWhenInvalid()
        {
            var services = new ServiceCollection().AddJudging(S(
                "Judge:RunnerUser", "brik-runner", "Judge:RunnerPassword", "x", "Judge:AllowDemoMode", "banana"));
            Assert.IsType<LocalProcessCodeRunner>(services.BuildServiceProvider().GetRequiredService<ICodeRunner>());
        }

        [Fact]
        public void AddJudging_NoCredentials_InvalidFlag_Throws()
        {
            Assert.Throws<ConfigurationErrorsException>(
                () => new ServiceCollection().AddJudging(S("Judge:AllowDemoMode", "yes")));
        }

        [Theory]
        [InlineData(null, false)]
        [InlineData("", false)]
        [InlineData("   ", false)]
        [InlineData("false", false)]
        [InlineData("FALSE", false)]
        [InlineData(" False ", false)]
        [InlineData("true", true)]
        [InlineData("True", true)]
        [InlineData(" TRUE ", true)]
        public void IsDemoModeAllowed_Parses(string raw, bool expected)
        {
            Assert.Equal(expected, JudgingServiceCollectionExtensions.IsDemoModeAllowed(S("Judge:AllowDemoMode", raw)));
        }

        [Theory]
        [InlineData("yes")]
        [InlineData("1")]
        [InlineData("0")]
        [InlineData("tru")]
        public void IsDemoModeAllowed_Invalid_Throws(string raw)
        {
            Assert.Throws<ConfigurationErrorsException>(
                () => JudgingServiceCollectionExtensions.IsDemoModeAllowed(S("Judge:AllowDemoMode", raw)));
        }
    }

    public sealed class SlotPoolQuarantineTests
    {
        [Fact]
        public async Task Quarantine_RentedSlot_ReducesHealthy_AndMarksSlot()
        {
            var pool = new SlotPool(2);
            var slot = await pool.RentAsync(CancellationToken.None);

            pool.Quarantine(slot);

            Assert.Equal(1, pool.HealthyCount);
            Assert.True(pool.IsQuarantined(slot));
            Assert.Equal(1, pool.AvailableCount);
        }

        [Fact]
        public async Task Quarantine_Slot_IsNeverRentedAgain()
        {
            var pool = new SlotPool(2);
            var bad = await pool.RentAsync(CancellationToken.None);
            pool.Quarantine(bad);

            for (var i = 0; i < 5; i++)
            {
                var s = await pool.RentAsync(CancellationToken.None);
                Assert.NotEqual(bad, s);
                pool.Return(s);
            }
        }

        [Fact]
        public void Quarantine_And_Return_OfNotRentedSlot_ThrowInvalidOperation()
        {
            var pool = new SlotPool(2);
            Assert.Throws<InvalidOperationException>(() => pool.Quarantine(0));
            Assert.Throws<InvalidOperationException>(() => pool.Return(1));
        }

        [Fact]
        public async Task Return_Twice_And_QuarantineAfterReturn_Throw()
        {
            var pool = new SlotPool(1);
            var s = await pool.RentAsync(CancellationToken.None);
            pool.Return(s);
            Assert.Throws<InvalidOperationException>(() => pool.Return(s));
            Assert.Throws<InvalidOperationException>(() => pool.Quarantine(s));
        }

        [Fact]
        public async Task Return_AfterQuarantine_Throws()
        {
            var pool = new SlotPool(2);
            var s = await pool.RentAsync(CancellationToken.None);
            pool.Quarantine(s);
            Assert.Throws<InvalidOperationException>(() => pool.Return(s));
        }

        [Fact]
        public void Quarantine_And_IsQuarantined_OutOfRange_Throw()
        {
            var pool = new SlotPool(2);
            Assert.Throws<ArgumentOutOfRangeException>(() => pool.Quarantine(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => pool.Quarantine(2));
            Assert.Throws<ArgumentOutOfRangeException>(() => pool.IsQuarantined(2));
        }

        [Fact]
        public async Task Rent_WhenAllQuarantined_FailsFast()
        {
            var pool = new SlotPool(1);
            pool.Quarantine(await pool.RentAsync(CancellationToken.None));
            Assert.Equal(0, pool.HealthyCount);

            var rent = pool.RentAsync(CancellationToken.None);
            var finished = await Task.WhenAny(rent, Task.Delay(5000));
            Assert.Same(rent, finished);
            var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => rent);
            Assert.Equal(SlotPool.NoHealthySlotMessage, ex.Message);
        }

        [Fact]
        public async Task Rent_Waiters_AreAllWokenAndThrow_WhenLastHealthySlotQuarantined()
        {
            var pool = new SlotPool(1);
            var held = await pool.RentAsync(CancellationToken.None);
            var waiters = Enumerable.Range(0, 3).Select(i => pool.RentAsync(CancellationToken.None)).ToArray();
            await Task.Delay(100);
            Assert.All(waiters, w => Assert.False(w.IsCompleted));

            pool.Quarantine(held);

            var all = Task.WhenAll(waiters.Select(async w =>
            {
                await Assert.ThrowsAsync<InvalidOperationException>(() => w);
            }));
            Assert.Same(all, await Task.WhenAny(all, Task.Delay(5000)));
            await all;
        }

        [Fact]
        public async Task Rent_Waiter_StillGetsSlot_WhenAnotherHealthySlotIsReturned()
        {
            var pool = new SlotPool(2);
            var a = await pool.RentAsync(CancellationToken.None);
            var b = await pool.RentAsync(CancellationToken.None);
            var waiter = pool.RentAsync(CancellationToken.None);

            pool.Quarantine(a);
            pool.Return(b);

            Assert.Same(waiter, await Task.WhenAny(waiter, Task.Delay(5000)));
            Assert.Equal(b, await waiter);
        }
    }

    public sealed class SlotDirectoryExtendedPathTests : IDisposable
    {
        private readonly string _root = Path.Combine(Path.GetTempPath(), "brik-ext-" + Guid.NewGuid().ToString("N"));

        public SlotDirectoryExtendedPathTests() { Directory.CreateDirectory(_root); }

        public void Dispose()
        {
            try { SlotDirectory.Clean(_root); Directory.Delete(_root, false); } catch (Exception) { }
        }

        [Fact]
        public void ToExtendedPath_Drive_AddsPrefix()
        {
            Assert.Equal(@"\\?\C:\a", SlotDirectory.ToExtendedPath(@"C:\a"));
        }

        [Fact]
        public void ToExtendedPath_Unc_UsesUncForm()
        {
            Assert.Equal(@"\\?\UNC\srv\share\a", SlotDirectory.ToExtendedPath(@"\\srv\share\a"));
        }

        [Fact]
        public void ToExtendedPath_AlreadyExtended_Unchanged()
        {
            Assert.Equal(@"\\?\C:\a", SlotDirectory.ToExtendedPath(@"\\?\C:\a"));
            Assert.Equal(@"\\?\UNC\srv\share", SlotDirectory.ToExtendedPath(@"\\?\UNC\srv\share"));
        }

        [Fact]
        public void Clean_TreeDeeperThanMaxPath_IsRemoved()
        {
            var deep = SlotDirectory.ToExtendedPath(_root);
            for (var i = 0; i < 8; i++) deep += @"\" + new string('d', 50);
            Directory.CreateDirectory(deep);
            File.WriteAllText(deep + @"\f.txt", "x");
            Assert.True(deep.Length > 260);

            SlotDirectory.Clean(_root);

            Assert.Empty(Directory.GetFileSystemEntries(_root));
        }

        [Fact]
        public void Clean_ReservedAndTrailingDotSpaceNames_AreRemoved()
        {
            var ext = SlotDirectory.ToExtendedPath(_root);
            File.WriteAllText(ext + @"\nul", "x");
            File.WriteAllText(ext + @"\dot.", "x");
            File.WriteAllText(ext + @"\space ", "x");
            Directory.CreateDirectory(ext + @"\dir.");
            File.WriteAllText(ext + @"\dir.\inner ", "x");

            SlotDirectory.Clean(_root);

            Assert.Empty(Directory.GetFileSystemEntries(SlotDirectory.ToExtendedPath(_root)));
        }

        [Fact]
        public void Clean_ReadOnlyFileInLongPath_IsRemoved()
        {
            var deep = SlotDirectory.ToExtendedPath(_root) + @"\" + new string('r', 200) + @"\" + new string('s', 100);
            Directory.CreateDirectory(deep);
            var file = deep + @"\ro.txt";
            File.WriteAllText(file, "x");
            File.SetAttributes(file, FileAttributes.ReadOnly);

            SlotDirectory.Clean(_root);

            Assert.Empty(Directory.GetFileSystemEntries(_root));
        }

        [JunctionFact]
        public void Clean_JunctionInsideLongTree_DoesNotDeleteTarget()
        {
            var outside = Path.Combine(_root, "outside");
            Directory.CreateDirectory(outside);
            File.WriteAllText(Path.Combine(outside, "keep.txt"), "keep");
            var slot = Path.Combine(_root, "slot");
            var nested = Path.Combine(slot, "a", "b");
            Directory.CreateDirectory(nested);
            Assert.True(SessionTestHelper.TryCreateJunction(Path.Combine(nested, "link"), outside));

            SlotDirectory.Clean(slot);

            Assert.Empty(Directory.GetFileSystemEntries(slot));
            Assert.True(File.Exists(Path.Combine(outside, "keep.txt")));
        }
    }

    /// <summary>Runner/session behaviour with quarantine, on a TEMP judge root (never the real C:\brik-judge\slots).</summary>
    public sealed class LocalProcessCodeRunnerQuarantineTests : IDisposable
    {
        private readonly string _root = Path.Combine(Path.GetTempPath(), "brik-q-" + Guid.NewGuid().ToString("N"));
        private readonly List<string> _denied = new List<string>();
        private readonly SandboxLimits _limits = new SandboxLimits(1000, 64, 1024);

        public LocalProcessCodeRunnerQuarantineTests()
        {
            for (var i = 0; i < 2; i++) Directory.CreateDirectory(Path.Combine(_root, "slots", i.ToString()));
        }

        public void Dispose()
        {
            foreach (var d in _denied) ResetAcl(d);
            try { SlotDirectory.Clean(_root + @"\slots\0"); SlotDirectory.Clean(_root + @"\slots\1"); } catch (Exception) { }
            try { Directory.Delete(_root, true); } catch (Exception) { }
        }

        private static void ResetAcl(string dir)
        {
            try
            {
                var psi = new ProcessStartInfo("icacls.exe", "\"" + dir + "\" /reset /T /C /Q")
                { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true };
                using (var p = Process.Start(psi)) { p.StandardOutput.ReadToEnd(); p.StandardError.ReadToEnd(); p.WaitForExit(); }
            }
            catch (Exception) { }
        }

        /// <summary>Creates slots\N\poison\f.txt and denies the current user list/delete on "poison".</summary>
        private void Poison(int slot)
        {
            var poison = Path.Combine(_root, "slots", slot.ToString(), "poison");
            Directory.CreateDirectory(poison);
            File.WriteAllText(Path.Combine(poison, "f.txt"), "x");
            _denied.Add(poison);

            var sec = Directory.GetAccessControl(poison);
            sec.AddAccessRule(new FileSystemAccessRule(
                WindowsIdentity.GetCurrent().User,
                FileSystemRights.ListDirectory | FileSystemRights.Delete | FileSystemRights.DeleteSubdirectoriesAndFiles,
                AccessControlType.Deny));
            Directory.SetAccessControl(poison, sec);
        }

        private JudgeOptions Options() { return new JudgeOptions(_root, 2, 20000, 200); }

        private LocalProcessCodeRunner Runner(SlotPool pool)
        {
            var factory = new LanguageProfileFactory(new ILanguageProfile[] { new PythonProfile(), new CSharpProfile() });
            return new LocalProcessCodeRunner(factory, new ProcessRunner(null), pool, Options());
        }

        /// <summary>
        /// B finds its slot unusable (quarantines it) and then waits for A's slot, the only healthy one left;
        /// it must neither hang forever once cancelled nor quarantine A's slot.
        /// </summary>
        private async Task StartBExpectingToWait(LocalProcessCodeRunner runner)
        {
            using (var cts = new CancellationTokenSource(1500))
            {
                await Assert.ThrowsAnyAsync<OperationCanceledException>(
                    () => runner.StartAsync(Language.Python, "print(2)", _limits, cts.Token));
            }
        }

        [Fact]
        public void IsSlotFault_Classification()
        {
            Assert.True(LocalProcessCodeRunner.IsSlotFault(new IOException()));
            Assert.True(LocalProcessCodeRunner.IsSlotFault(new DirectoryNotFoundException()));
            Assert.True(LocalProcessCodeRunner.IsSlotFault(new UnauthorizedAccessException()));
            Assert.False(LocalProcessCodeRunner.IsSlotFault(new OperationCanceledException()));
            Assert.False(LocalProcessCodeRunner.IsSlotFault(new InvalidOperationException()));
            Assert.False(LocalProcessCodeRunner.IsSlotFault(new ArgumentException()));
        }

        [Fact]
        public async Task StartAsync_MissingSlotDirectory_QuarantinesIt_AndOtherSlotStillWorks()
        {
            Directory.Delete(Path.Combine(_root, "slots", "0"));
            var pool = new SlotPool(2);
            var runner = Runner(pool);

            var a = await runner.StartAsync(Language.Python, "print(1)", _limits, CancellationToken.None);
            try
            {
                Assert.True(File.Exists(Path.Combine(_root, "slots", "1", "main.py")));

                // A holds slot 1, so B can only try slot 0 (if A did not already hit and quarantine it).
                await StartBExpectingToWait(runner);
            }
            finally { a.Dispose(); }

            Assert.True(pool.IsQuarantined(0));
            Assert.False(pool.IsQuarantined(1));
            Assert.Equal(1, pool.HealthyCount);
            Assert.Equal(1, pool.AvailableCount);
        }

        [Fact]
        public async Task StartAsync_AllSlotsMissing_ThrowsInvalidOperationWithInner()
        {
            Directory.Delete(Path.Combine(_root, "slots", "0"));
            Directory.Delete(Path.Combine(_root, "slots", "1"));
            var pool = new SlotPool(2);

            var ex = await Assert.ThrowsAsync<InvalidOperationException>(
                () => Runner(pool).StartAsync(Language.Python, "print(1)", _limits, CancellationToken.None));

            Assert.IsType<DirectoryNotFoundException>(ex.InnerException);
            Assert.Equal(0, pool.HealthyCount);
        }

        [Fact]
        public async Task StartAsync_UncleanableSlot_IsQuarantined_AndNeverHandedOut()
        {
            Poison(0);
            var pool = new SlotPool(2);
            var runner = Runner(pool);

            var a = await runner.StartAsync(Language.Python, "print(1)", _limits, CancellationToken.None);
            try
            {
                // Whichever slot A got, B ends up on slot 0 (poisoned) and gets it quarantined.
                await StartBExpectingToWait(runner);
            }
            finally { a.Dispose(); }

            Assert.True(pool.IsQuarantined(0));
            Assert.False(pool.IsQuarantined(1));
            Assert.Equal(1, pool.HealthyCount);
        }

        [Fact]
        public async Task StartAsync_AllSlotsUncleanable_ThrowsWithUnauthorizedInner()
        {
            Poison(0);
            Poison(1);
            var pool = new SlotPool(2);

            var ex = await Assert.ThrowsAsync<InvalidOperationException>(
                () => Runner(pool).StartAsync(Language.Python, "print(1)", _limits, CancellationToken.None));

            Assert.IsType<UnauthorizedAccessException>(ex.InnerException);
            Assert.Equal(0, pool.HealthyCount);
            Assert.True(pool.IsQuarantined(0));
            Assert.True(pool.IsQuarantined(1));
        }

        [Fact]
        public async Task StartAsync_CancelledWhileCleaning_ReturnsSlotWithoutQuarantine()
        {
            Poison(0);
            var pool = new SlotPool(1);
            using (var cts = new CancellationTokenSource(30))
            {
                await Assert.ThrowsAnyAsync<OperationCanceledException>(
                    () => Runner(pool).StartAsync(Language.Python, "print(1)", _limits, cts.Token));
            }

            Assert.False(pool.IsQuarantined(0));
            Assert.Equal(1, pool.HealthyCount);
            Assert.Equal(1, pool.AvailableCount);
        }

        [Fact]
        public async Task StartAsync_CancelledWhileWaitingForSlot_DoesNotQuarantine()
        {
            var pool = new SlotPool(1);
            var held = await pool.RentAsync(CancellationToken.None);
            using (var cts = new CancellationTokenSource(50))
            {
                await Assert.ThrowsAnyAsync<OperationCanceledException>(
                    () => Runner(pool).StartAsync(Language.Python, "print(1)", _limits, cts.Token));
            }

            Assert.Equal(1, pool.HealthyCount);
            pool.Return(held);
        }

        [Fact]
        public async Task Session_Dispose_WhenCleanFails_QuarantinesSlot_AndStaysIdempotent()
        {
            var pool = new SlotPool(1);
            var s = await Runner(pool).StartAsync(Language.Python, "print(1)", _limits, CancellationToken.None);
            Poison(0); // user code "left" an undeletable directory

            s.Dispose();
            s.Dispose();

            Assert.True(pool.IsQuarantined(0));
            Assert.Equal(0, pool.HealthyCount);
        }

        [Fact]
        public async Task Session_Dispose_WhenCleanOk_ReturnsSlot_NotQuarantined()
        {
            var pool = new SlotPool(1);
            var s = await Runner(pool).StartAsync(Language.Python, "print(1)", _limits, CancellationToken.None);

            s.Dispose();

            Assert.False(pool.IsQuarantined(0));
            Assert.Equal(1, pool.AvailableCount);
        }
    }
}
