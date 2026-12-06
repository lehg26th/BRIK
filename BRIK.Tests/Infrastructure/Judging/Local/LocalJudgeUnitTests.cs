using System;
using System.Collections.Specialized;
using System.Configuration;
using System.Linq;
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
    public sealed class SandboxLimitsTests
    {
        [Theory]
        [InlineData(0, 256, 1024)]
        [InlineData(-1, 256, 1024)]
        [InlineData(1000, 0, 1024)]
        [InlineData(1000, -5, 1024)]
        [InlineData(1000, 256, 0)]
        [InlineData(1000, 256, -1)]
        [InlineData(1000, 256, SandboxLimits.MaxOutputBytesCeiling + 1)]
        public void Constructor_InvalidValue_Throws(int time, int mem, int output)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new SandboxLimits(time, mem, output));
        }

        [Theory]
        [InlineData(1, 1, 1)]
        [InlineData(1000, 256, SandboxLimits.MaxOutputBytesCeiling)]
        public void Constructor_BoundaryValues_Accepted(int time, int mem, int output)
        {
            var l = new SandboxLimits(time, mem, output);
            Assert.Equal(time, l.TimeLimitMs);
            Assert.Equal(mem, l.MemoryLimitMb);
            Assert.Equal(output, l.MaxOutputBytes);
        }

        [Fact]
        public void Ceiling_Is64MiB()
        {
            Assert.Equal(64 * 1024 * 1024, SandboxLimits.MaxOutputBytesCeiling);
        }

        [Fact]
        public void CompileResult_NotNeeded_IsSuccessWithoutMessage()
        {
            Assert.True(CompileResult.NotNeeded.Success);
            Assert.Null(CompileResult.NotNeeded.Message);
        }
    }

    public sealed class JudgeOptionsTests
    {
        private static NameValueCollection Settings(params string[] kv)
        {
            var c = new NameValueCollection();
            for (var i = 0; i < kv.Length; i += 2) c[kv[i]] = kv[i + 1];
            return c;
        }

        [Fact]
        public void FromAppSettings_Empty_UsesDefaults()
        {
            var o = JudgeOptions.FromAppSettings(new NameValueCollection());
            Assert.Equal(@"C:\brik-judge", o.JudgeRoot);
            Assert.Equal(4, o.SlotCount);
            Assert.Equal(20000, o.CompileTimeoutMs);
            Assert.Equal(200, o.ExecOverheadMs);
        }

        [Fact]
        public void FromAppSettings_ValidValues_AreUsed_AndTrailingSeparatorTrimmed()
        {
            var o = JudgeOptions.FromAppSettings(Settings(
                "Judge:Root", @"D:\judge\", "Judge:Slots", "8", "Judge:CompileTimeoutMs", "5000", "Judge:ExecOverheadMs", "0"));
            Assert.Equal(@"D:\judge", o.JudgeRoot);
            Assert.Equal(8, o.SlotCount);
            Assert.Equal(5000, o.CompileTimeoutMs);
            Assert.Equal(0, o.ExecOverheadMs);
        }

        [Theory]
        [InlineData("Judge:Slots", "1")]
        [InlineData("Judge:Slots", "64")]
        [InlineData("Judge:CompileTimeoutMs", "1000")]
        [InlineData("Judge:CompileTimeoutMs", "120000")]
        [InlineData("Judge:ExecOverheadMs", "0")]
        [InlineData("Judge:ExecOverheadMs", "5000")]
        public void FromAppSettings_BoundaryValid_Accepted(string key, string value)
        {
            Assert.NotNull(JudgeOptions.FromAppSettings(Settings(key, value)));
        }

        [Theory]
        [InlineData("Judge:Slots", "0")]
        [InlineData("Judge:Slots", "65")]
        [InlineData("Judge:Slots", "-1")]
        [InlineData("Judge:Slots", "abc")]
        [InlineData("Judge:CompileTimeoutMs", "999")]
        [InlineData("Judge:CompileTimeoutMs", "120001")]
        [InlineData("Judge:ExecOverheadMs", "-1")]
        [InlineData("Judge:ExecOverheadMs", "5001")]
        [InlineData("Judge:ExecOverheadMs", "1.5")]
        [InlineData("Judge:Root", "judge")]
        [InlineData("Judge:Root", @"..\judge")]
        [InlineData("Judge:Root", @"C:judge")]
        [InlineData("Judge:Root", @"\judge")]
        public void FromAppSettings_Invalid_ThrowsConfigurationErrors(string key, string value)
        {
            Assert.Throws<ConfigurationErrorsException>(() => JudgeOptions.FromAppSettings(Settings(key, value)));
        }

        [Fact]
        public void FromAppSettings_Null_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => JudgeOptions.FromAppSettings(null));
        }

        [Fact]
        public void GetSlotDirectory_ReturnsRootSlotsN_AndRejectsUnknownSlot()
        {
            var o = new JudgeOptions(@"C:\brik-judge", 2, 20000, 200);
            Assert.Equal(@"C:\brik-judge\slots\1", o.GetSlotDirectory(1));
            Assert.Throws<ArgumentOutOfRangeException>(() => o.GetSlotDirectory(2));
            Assert.Throws<ArgumentOutOfRangeException>(() => o.GetSlotDirectory(-1));
        }

        [Fact]
        public void AddJudging_RegistersLocalRunner()
        {
            var services = new ServiceCollection();
            services.AddJudging(new JudgeOptions(@"C:\brik-judge", 2, 20000, 200), null);
            var provider = services.BuildServiceProvider();
            Assert.IsType<LocalProcessCodeRunner>(provider.GetRequiredService<ICodeRunner>());
        }

        [Fact]
        public void IsDemoMode_WithoutCredentials_True()
        {
            Assert.True(JudgingServiceCollectionExtensions.IsDemoMode(new NameValueCollection()));
            Assert.True(JudgingServiceCollectionExtensions.IsDemoMode(Settings("Judge:RunnerUser", "brik-runner")));
        }

        [Fact]
        public void IsDemoMode_WithCredentials_False()
        {
            Assert.False(JudgingServiceCollectionExtensions.IsDemoMode(
                Settings("Judge:RunnerUser", "brik-runner", "Judge:RunnerPassword", "x")));
        }
    }

    public sealed class SlotPoolTests
    {
        [Fact]
        public void Constructor_NonPositive_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new SlotPool(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new SlotPool(-1));
        }

        [Fact]
        public async Task Rent_ThenReturn_RestoresAvailability()
        {
            var pool = new SlotPool(2);
            var slot = await pool.RentAsync(CancellationToken.None);
            Assert.Equal(1, pool.AvailableCount);
            pool.Return(slot);
            Assert.Equal(2, pool.AvailableCount);
        }

        [Fact]
        public async Task Rent_InParallel_NeverReturnsSameSlotTwice()
        {
            var pool = new SlotPool(8);
            var slots = await Task.WhenAll(Enumerable.Range(0, 8).Select(i => Task.Run(() => pool.RentAsync(CancellationToken.None))));
            Assert.Equal(8, slots.Distinct().Count());
            Assert.All(slots, s => Assert.InRange(s, 0, 7));
        }

        [Fact]
        public async Task Rent_WhenExhausted_WaitsUntilReturned()
        {
            var pool = new SlotPool(1);
            var first = await pool.RentAsync(CancellationToken.None);
            var waiting = pool.RentAsync(CancellationToken.None);
            await Task.Delay(100);
            Assert.False(waiting.IsCompleted);

            pool.Return(first);
            var second = await waiting;
            Assert.Equal(first, second);
        }

        [Fact]
        public async Task Rent_WhenExhaustedAndCancelled_ThrowsOperationCanceled()
        {
            var pool = new SlotPool(1);
            await pool.RentAsync(CancellationToken.None);
            using (var cts = new CancellationTokenSource(50))
            {
                await Assert.ThrowsAnyAsync<OperationCanceledException>(() => pool.RentAsync(cts.Token));
            }
            Assert.Equal(0, pool.AvailableCount);
        }

        [Fact]
        public void Return_UnknownSlot_Throws()
        {
            var pool = new SlotPool(2);
            Assert.Throws<ArgumentOutOfRangeException>(() => pool.Return(2));
            Assert.Throws<ArgumentOutOfRangeException>(() => pool.Return(-1));
        }
    }

    public sealed class LanguageProfileTests
    {
        private const string Root = @"C:\brik-judge";
        private const string Slot = @"C:\brik-judge\slots\3";

        [Fact]
        public void Python_Run_UsesIsolatedUtf8Interpreter()
        {
            var p = new PythonProfile();
            var cmd = p.Run(Root, Slot);
            Assert.Equal(@"C:\brik-judge\python\python.exe", cmd.Exe);
            Assert.Equal(new[] { "-I", "-B", "-X", "utf8", @"C:\brik-judge\slots\3\main.py" }, cmd.Args.ToArray());
            Assert.Equal("main.py", p.SourceFileName);
            Assert.Null(p.Compile(Root, Slot));
        }

        [Fact]
        public void CSharp_Compile_UsesCscWithPinnedLanguageVersion()
        {
            var p = new CSharpProfile();
            var cmd = p.Compile(Root, Slot);
            Assert.Equal(@"C:\brik-judge\roslyn\csc.exe", cmd.Exe);
            Assert.Equal(
                new[] { "-nologo", "-optimize+", "-langversion:7.3", "-target:exe",
                        "-main:__BrikJudgeDriver", @"-out:C:\brik-judge\slots\3\main.exe", @"C:\brik-judge\slots\3\main.cs" },
                cmd.Args.ToArray());
            Assert.Equal("main.cs", p.SourceFileName);
        }

        [Fact]
        public void CSharp_EntryPointClass_MatchesDriverClassName()
        {
            Assert.Equal(BRIK.Application.Judging.CSharpJudgeDriverStrategy.DriverClassName, CSharpProfile.EntryPointClass);
            Assert.Equal("__BrikJudgeDriver", CSharpProfile.EntryPointClass);
        }

        [Fact]
        public void CSharp_Run_ExecutesMainExeInSlot()
        {
            var cmd = new CSharpProfile().Run(Root, Slot);
            Assert.Equal(@"C:\brik-judge\slots\3\main.exe", cmd.Exe);
            Assert.Empty(cmd.Args);
        }

        [Fact]
        public void Cpp_Compile_UsesMinGwGppWithCpp17AndStatic()
        {
            var p = new CppProfile();
            var cmd = p.Compile(Root, Slot);
            Assert.Equal(@"C:\brik-judge\mingw\bin\g++.exe", cmd.Exe);
            Assert.Equal(
                new[] { "-O2", "-std=c++17", "-static", "-o", @"C:\brik-judge\slots\3\main.exe", @"C:\brik-judge\slots\3\main.cpp" },
                cmd.Args.ToArray());
            Assert.Equal("main.cpp", p.SourceFileName);
        }

        [Fact]
        public void Cpp_Run_ExecutesMainExeInSlot()
        {
            var cmd = new CppProfile().Run(Root, Slot);
            Assert.Equal(@"C:\brik-judge\slots\3\main.exe", cmd.Exe);
            Assert.Empty(cmd.Args);
        }

        [Fact]
        public void Factory_ReturnsProfileByLanguage()
        {
            var f = new LanguageProfileFactory(new ILanguageProfile[] { new PythonProfile(), new CSharpProfile(), new CppProfile() });
            Assert.IsType<PythonProfile>(f.Get(Language.Python));
            Assert.IsType<CSharpProfile>(f.Get(Language.CSharp));
            Assert.IsType<CppProfile>(f.Get(Language.Cpp));
        }

        [Fact]
        public void Factory_UnsupportedLanguage_ThrowsNotSupported()
        {
            var f = new LanguageProfileFactory(new ILanguageProfile[] { new PythonProfile(), new CSharpProfile(), new CppProfile() });
            Assert.Throws<NotSupportedException>(() => f.Get((Language)99));
        }

        [Fact]
        public void Factory_DuplicateLanguage_Throws()
        {
            Assert.Throws<ArgumentException>(
                () => new LanguageProfileFactory(new ILanguageProfile[] { new PythonProfile(), new PythonProfile() }));
        }
    }
}
