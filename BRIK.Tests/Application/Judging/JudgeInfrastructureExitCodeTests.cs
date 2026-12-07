using System;
using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Judging;
using BRIK.Application.Problems.Signatures;
using BRIK.Domain.Entities;
using BRIK.Domain.Enums;
using BRIK.Domain.ValueObjects;
using BRIK.Tests.TestUtilities;
using Xunit;

namespace BRIK.Tests.Application.Judging
{
    /// <summary>
    /// Finding N1 (docs/audits/t42-judge-open-findings.md): a child process that dies at start-up because of a
    /// Windows infrastructure failure (NTSTATUS loader errors) must end as InternalError, never RE / CE.
    /// A genuine user crash stays RE, MLE heuristic wins over the infra rule, exit 0 stays AC.
    /// </summary>
    public class JudgeInfrastructureExitCodeTests
    {
        private const string IncSignature =
            "{\"name\":\"inc\",\"params\":[{\"name\":\"x\",\"type\":\"int\"}],\"returns\":\"int\"}";

        private static int Nt(uint status)
        {
            return unchecked((int)status);
        }

        public static readonly object[][] InfraCodes =
        {
            new object[] { Nt(0xC0000142) }, // STATUS_DLL_INIT_FAILED
            new object[] { Nt(0xC0000135) }, // STATUS_DLL_NOT_FOUND
            new object[] { Nt(0xC0000139) }, // STATUS_ENTRYPOINT_NOT_FOUND
            new object[] { Nt(0xC000007B) }, // STATUS_INVALID_IMAGE_FORMAT
            new object[] { Nt(0xC0000143) }, // STATUS_MISSING_SYSTEMFILE
            new object[] { Nt(0xC0000022) }  // STATUS_ACCESS_DENIED
        };

        public static readonly object[][] UserCrashCodes =
        {
            new object[] { Nt(0xC0000005) }, // access violation
            new object[] { Nt(0xC00000FD) }, // stack overflow
            new object[] { Nt(0xC0000094) }, // integer divide by zero
            new object[] { Nt(0xC0000409) }, // stack buffer overrun / fail-fast
            new object[] { 1 }
        };

        private static async Task<JudgeOutcome> JudgeAsync(Func<int, RunResult> onRun, CompileResult compile = null)
        {
            var parser = new FunctionSignatureParser();
            var builder = new JudgeProgramBuilder(parser,
                new IJudgeDriverStrategy[]
                {
                    new PythonJudgeDriverStrategy(),
                    new CSharpJudgeDriverStrategy(),
                    new CppJudgeDriverStrategy()
                });

            var runner = new FakeCodeRunner();
            runner.Session.Compile = compile ?? CompileResult.NotNeeded;
            runner.Session.OnRun = (stdin, n, ct) => onRun(n);

            var problem = Problem.Create("Inc", Slug.Create("inc"), "Add one.", Difficulty.Easy, IncSignature, 1500, 128, DomainTestHelper.Now)
                .WithId(5);
            problem.AddTestCase("in1", "ok1", false, 1, DomainTestHelper.Now);
            problem.AddTestCase("in2", "ok2", false, 2, DomainTestHelper.Now);

            var submission = Submission.Create(3, 5, Language.Python, SubmissionKind.Run, "def inc(x): return x + 1", DomainTestHelper.Now)
                .WithId(11);
            submission.StartJudging();

            return await new RunJudge(runner, builder, parser).JudgeAsync(submission, problem, CancellationToken.None);
        }

        [Theory]
        [MemberData("InfraCodes")]
        public async Task Judge_InfrastructureExitCode_ReturnsInternalError(int exitCode)
        {
            var outcome = await JudgeAsync(n => new RunResult(false, false, exitCode, "", false, 5));

            Assert.Equal(Verdict.InternalError, outcome.Verdict);
        }

        [Theory]
        [MemberData("UserCrashCodes")]
        public async Task Judge_UserCrashExitCode_ReturnsRuntimeError(int exitCode)
        {
            var outcome = await JudgeAsync(n => new RunResult(false, false, exitCode, "", false, 5));

            Assert.Equal(Verdict.RuntimeError, outcome.Verdict);
        }

        [Theory]
        [MemberData("InfraCodes")]
        public async Task Judge_InfrastructureExitCodeWithMemoryHeuristic_StillMemoryLimitExceeded(int exitCode)
        {
            var outcome = await JudgeAsync(n => new RunResult(false, true, exitCode, "", false, 5));

            Assert.Equal(Verdict.MemoryLimitExceeded, outcome.Verdict);
        }

        [Fact]
        public async Task Judge_InfrastructureExitCodeOnSecondTest_ReturnsInternalErrorNotPartialRe()
        {
            var outcome = await JudgeAsync(n => n == 1
                ? new RunResult(false, false, 0, "ok1\n", false, 5)
                : new RunResult(false, false, Nt(0xC0000142), "", false, 5));

            Assert.Equal(Verdict.InternalError, outcome.Verdict);
        }

        [Fact]
        public async Task Judge_ExitZeroWithCorrectOutput_IsAccepted()
        {
            var outcome = await JudgeAsync(n => new RunResult(false, false, 0, "ok" + n + "\n", false, 5));

            Assert.Equal(Verdict.Accepted, outcome.Verdict);
        }

        [Fact]
        public async Task Judge_CompileSucceeded_ThenCorrectRun_IsAccepted()
        {
            var outcome = await JudgeAsync(n => new RunResult(false, false, 0, "ok" + n + "\n", false, 5),
                new CompileResult(true, null));

            Assert.Equal(Verdict.Accepted, outcome.Verdict);
        }

        [Fact]
        public async Task Judge_RealCompileError_StillCompilationError()
        {
            var outcome = await JudgeAsync(n => new RunResult(false, false, 0, "ok\n", false, 5),
                new CompileResult(false, "main.cs(1,1): error CS1002: ; expected"));

            Assert.Equal(Verdict.CompilationError, outcome.Verdict);
        }
    }
}
