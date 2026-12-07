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
    /// <summary>
    /// Finding N1, compile step: a compiler process that dies with a Windows loader/infrastructure NTSTATUS is
    /// not a user compilation error. LocalSandboxSession must NOT report it as CompileResult(false, ...) (= CE);
    /// the test accepts any failure that surfaces as an exception (JudgeService turns it into InternalError).
    /// The "compiler" is cmd.exe /c exit N, so the test needs no toolchain (no Judge category).
    /// </summary>
    public sealed class LocalSandboxSessionCompileExitCodeTests : IDisposable
    {
        private readonly string _slotDir = Path.Combine(Path.GetTempPath(), "brik-compile-exit-" + Guid.NewGuid().ToString("N"));
        private readonly SlotPool _pool = new SlotPool(1);
        private static readonly JudgeOptions Options = new JudgeOptions(@"C:\brik-judge", 1, 20000, 200);

        public LocalSandboxSessionCompileExitCodeTests() { Directory.CreateDirectory(_slotDir); }

        public void Dispose()
        {
            try { Directory.Delete(_slotDir, true); } catch (Exception) { }
        }

        private sealed class ExitingCompilerProfile : ILanguageProfile
        {
            private readonly int _exitCode;

            public ExitingCompilerProfile(int exitCode) { _exitCode = exitCode; }

            public Language Language { get { return Language.CSharp; } }
            public string SourceFileName { get { return "main.cs"; } }

            public ToolCommand Compile(string judgeRoot, string slotDir)
            {
                return new ToolCommand(Path.Combine(Environment.SystemDirectory, "cmd.exe"),
                    "/c", "exit", _exitCode.ToString());
            }

            public ToolCommand Run(string judgeRoot, string slotDir)
            {
                throw new NotSupportedException();
            }
        }

        private async Task<LocalSandboxSession> NewSessionAsync(int compilerExitCode)
        {
            var slot = await _pool.RentAsync(CancellationToken.None);
            return new LocalSandboxSession(slot, _slotDir, new ExitingCompilerProfile(compilerExitCode),
                new SandboxLimits(1000, 64, 1024), new ProcessRunner(null), _pool, Options);
        }

        [Theory]
        [InlineData(unchecked((int)0xC0000142))] // DLL_INIT_FAILED
        [InlineData(unchecked((int)0xC0000135))] // DLL_NOT_FOUND
        [InlineData(unchecked((int)0xC0000139))] // ENTRYPOINT_NOT_FOUND
        [InlineData(unchecked((int)0xC000007B))] // INVALID_IMAGE_FORMAT
        [InlineData(unchecked((int)0xC0000143))] // MISSING_SYSTEMFILE
        [InlineData(unchecked((int)0xC0000022))] // ACCESS_DENIED
        public async Task CompileAsync_InfrastructureExitCode_IsNotReportedAsCompilationError(int exitCode)
        {
            var s = await NewSessionAsync(exitCode);
            try
            {
                CompileResult result = null;
                Exception error = null;
                try { result = await s.CompileAsync(CancellationToken.None); }
                catch (Exception ex) { error = ex; }

                Assert.True(error != null,
                    "Expected an infrastructure failure (exception) but CompileAsync returned Success="
                    + (result != null && result.Success) + ", i.e. a user compilation error.");
            }
            finally { s.Dispose(); }
        }

        [Fact]
        public async Task CompileAsync_ExitOne_IsCompilationError()
        {
            var s = await NewSessionAsync(1);
            try
            {
                var result = await s.CompileAsync(CancellationToken.None);
                Assert.False(result.Success);
            }
            finally { s.Dispose(); }
        }

        [Fact]
        public async Task CompileAsync_ExitZero_Succeeds()
        {
            var s = await NewSessionAsync(0);
            try
            {
                var result = await s.CompileAsync(CancellationToken.None);
                Assert.True(result.Success);
            }
            finally { s.Dispose(); }
        }
    }
}
