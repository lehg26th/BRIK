using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Judging;
using BRIK.Domain.Enums;
using BRIK.Infrastructure.Judging;
using BRIK.Infrastructure.Judging.Profiles;
using BRIK.Infrastructure.Judging.Sandbox;
using Xunit;

namespace BRIK.Tests.Infrastructure.Judging.Local
{
    /// <summary>Skips (not fails) when the judge toolchain or slots are not installed.</summary>
    public class JudgeToolFactAttribute : FactAttribute
    {
        public JudgeToolFactAttribute(params string[] requiredPaths)
        {
            foreach (var p in requiredPaths)
            {
                if (!File.Exists(p) && !Directory.Exists(p))
                {
                    Skip = p + " not found: run setup-local-judge.ps1 to enable Judge tests.";
                    return;
                }
            }
        }
    }

    public sealed class PyFactAttribute : JudgeToolFactAttribute
    {
        public PyFactAttribute() : base(@"C:\brik-judge\python\python.exe", @"C:\brik-judge\slots\0") { }
    }

    public sealed class CscFactAttribute : JudgeToolFactAttribute
    {
        public CscFactAttribute() : base(@"C:\brik-judge\roslyn\csc.exe", @"C:\brik-judge\slots\0") { }
    }

    public sealed class GppFactAttribute : JudgeToolFactAttribute
    {
        public GppFactAttribute() : base(@"C:\brik-judge\mingw\bin\g++.exe", @"C:\brik-judge\slots\0") { }
    }

    /// <summary>Real compile/run through LocalProcessCodeRunner in DEMO MODE (Job Object, current user). Sequential in one class.</summary>
    [Trait("Category", "Judge")]
    [Collection("JudgeSlots")]
    public sealed class LocalProcessCodeRunnerJudgeTests
    {
        private readonly JudgeOptions _options = new JudgeOptions(@"C:\brik-judge", 2, 20000, 200);
        private readonly SlotPool _pool = new SlotPool(2);
        private readonly SandboxLimits _limits = new SandboxLimits(2000, 256, 1024 * 1024);

        private LocalProcessCodeRunner NewRunner()
        {
            var factory = new LanguageProfileFactory(new ILanguageProfile[]
            {
                new PythonProfile(),
                new CSharpProfile(),
                new CppProfile()
            });
            return new LocalProcessCodeRunner(factory, new ProcessRunner(null), _pool, _options);
        }

        [PyFact]
        public async Task Python_ReadsUtf8Stdin_AndPrints()
        {
            using (var s = await NewRunner().StartAsync(Language.Python,
                "name = input()\nprint('Xin ch\u00e0o ' + name)", _limits, CancellationToken.None))
            {
                Assert.True((await s.CompileAsync(CancellationToken.None)).Success);
                var r = await s.RunAsync("B\u1ea1n \u0110\u1eb7ng\n", CancellationToken.None);
                Assert.Equal(0, r.ExitCode);
                Assert.False(r.TimedOut);
                Assert.Equal("Xin ch\u00e0o B\u1ea1n \u0110\u1eb7ng", r.Stdout.Trim());
            }
        }

        [PyFact]
        public async Task Python_InfiniteLoop_TimesOut()
        {
            var limits = new SandboxLimits(1000, 256, 1024);
            using (var s = await NewRunner().StartAsync(Language.Python, "while True:\n    pass", limits, CancellationToken.None))
            {
                await s.CompileAsync(CancellationToken.None);
                var r = await s.RunAsync("", CancellationToken.None);
                Assert.True(r.TimedOut);
                Assert.True(r.TimeMs < 4000, "elapsed " + r.TimeMs);
            }
        }

        [CscFact]
        public async Task CSharp_HelloWorld_CompilesAndRuns()
        {
            const string code = "using System; class __BrikJudgeDriver { static void Main() { Console.WriteLine(\"Hello \" + Console.ReadLine()); } }";
            using (var s = await NewRunner().StartAsync(Language.CSharp, code, _limits, CancellationToken.None))
            {
                var c = await s.CompileAsync(CancellationToken.None);
                Assert.True(c.Success, c.Message);
                var r = await s.RunAsync("world\n", CancellationToken.None);
                Assert.Equal(0, r.ExitCode);
                Assert.Equal("Hello world", r.Stdout.Trim());
            }
        }

        [CscFact]
        public async Task CSharp_SyntaxError_FailsWithoutLeakingPaths()
        {
            using (var s = await NewRunner().StartAsync(Language.CSharp, "class __BrikJudgeDriver { static void Main() { int x = ; } }", _limits, CancellationToken.None))
            {
                var c = await s.CompileAsync(CancellationToken.None);
                Assert.False(c.Success);
                Assert.Contains("error CS", c.Message);
                Assert.DoesNotContain("brik-judge", c.Message, StringComparison.OrdinalIgnoreCase);
                Assert.DoesNotContain(@"slots\", c.Message, StringComparison.OrdinalIgnoreCase);
                await Assert.ThrowsAsync<InvalidOperationException>(() => s.RunAsync("", CancellationToken.None));
            }
        }

        [PyFact]
        public async Task Dispose_CleansSlot_AndReturnsIt()
        {
            var s = await NewRunner().StartAsync(Language.Python, "print(1)", _limits, CancellationToken.None);
            Assert.Equal(1, _pool.AvailableCount);
            Assert.True(File.Exists(Path.Combine(@"C:\brik-judge\slots", "0", "main.py")) ||
                        File.Exists(Path.Combine(@"C:\brik-judge\slots", "1", "main.py")));

            s.Dispose();

            Assert.Equal(2, _pool.AvailableCount);
            Assert.False(File.Exists(Path.Combine(@"C:\brik-judge\slots", "0", "main.py")));
            Assert.False(File.Exists(Path.Combine(@"C:\brik-judge\slots", "1", "main.py")));
        }

        [GppFact]
        public async Task Cpp_HelloWorld_CompilesAndRuns()
        {
            const string code = "#include <iostream>\n#include <string>\nint main() { std::string s; std::getline(std::cin, s); std::cout << \"Hello \" << s << std::endl; return 0; }";
            using (var s = await NewRunner().StartAsync(Language.Cpp, code, _limits, CancellationToken.None))
            {
                var c = await s.CompileAsync(CancellationToken.None);
                Assert.True(c.Success, c.Message);
                var r = await s.RunAsync("world\n", CancellationToken.None);
                Assert.Equal(0, r.ExitCode);
                Assert.False(r.TimedOut);
                Assert.Equal("Hello world", r.Stdout.Trim());
            }
        }

        [GppFact]
        public async Task Cpp_SyntaxError_FailsWithoutLeakingPaths()
        {
            using (var s = await NewRunner().StartAsync(Language.Cpp, "int main() { int x = ; }", _limits, CancellationToken.None))
            {
                var c = await s.CompileAsync(CancellationToken.None);
                Assert.False(c.Success);
                Assert.Contains("error:", c.Message);
                Assert.DoesNotContain("brik-judge", c.Message, StringComparison.OrdinalIgnoreCase);
                Assert.DoesNotContain(@"slots\", c.Message, StringComparison.OrdinalIgnoreCase);
                await Assert.ThrowsAsync<InvalidOperationException>(() => s.RunAsync("", CancellationToken.None));
            }
        }

        [GppFact]
        public async Task Cpp_InfiniteLoop_TimesOut()
        {
            var limits = new SandboxLimits(1000, 256, 1024);
            using (var s = await NewRunner().StartAsync(Language.Cpp, "int main() { volatile int x = 0; while (true) x++; }", limits, CancellationToken.None))
            {
                var c = await s.CompileAsync(CancellationToken.None);
                Assert.True(c.Success, c.Message);
                var r = await s.RunAsync("", CancellationToken.None);
                Assert.True(r.TimedOut);
                Assert.True(r.TimeMs < 4000, "elapsed " + r.TimeMs);
            }
        }

        [GppFact]
        public async Task Cpp_SpawningChildProcess_IsBlockedByActiveProcessLimit()
        {
            const string code = "#include <cstdlib>\nint main() { int rc = std::system(\"cmd /c echo SPAWNED\"); return rc == 0 ? 0 : 1; }";
            using (var s = await NewRunner().StartAsync(Language.Cpp, code, _limits, CancellationToken.None))
            {
                var c = await s.CompileAsync(CancellationToken.None);
                Assert.True(c.Success, c.Message);
                var r = await s.RunAsync("", CancellationToken.None);
                Assert.NotEqual(0, r.ExitCode);
                Assert.DoesNotContain("SPAWNED", r.Stdout);
            }
        }

        [PyFact]
        public async Task UnsupportedLanguage_ThrowsNotSupported_WithoutTakingSlot()
        {
            await Assert.ThrowsAsync<NotSupportedException>(
                () => NewRunner().StartAsync((Language)99, "int main(){}", _limits, CancellationToken.None));
            Assert.Equal(2, _pool.AvailableCount);
        }
    }
}
