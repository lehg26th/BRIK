using System;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Judging;
using BRIK.Application.Problems.Signatures;
using BRIK.Domain.Common;
using BRIK.Domain.Entities;
using BRIK.Domain.Enums;
using BRIK.Domain.Events;
using BRIK.Domain.ValueObjects;
using BRIK.Tests.TestUtilities;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace BRIK.Tests.Application.Judging
{
    /// <summary>UC-07 / F-22 / F-25, BR-09..BR-12, NF-14 with a fake ICodeRunner (no process, no DB).</summary>
    public class JudgeServiceTests
    {
        private const string IncSignature =
            "{\"name\":\"inc\",\"params\":[{\"name\":\"x\",\"type\":\"int\"}],\"returns\":\"int\"}";

        private sealed class Spec
        {
            public string Input;
            public string Expected;
            public bool Hidden;
            public int Order;
        }

        private static Spec T(int order, bool hidden, string input = null, string expected = null)
        {
            return new Spec { Order = order, Hidden = hidden, Input = input ?? ("in" + order), Expected = expected ?? "ok" + order };
        }

        private sealed class Harness
        {
            public FakeJudgeSubmissionRepository Submissions = new FakeJudgeSubmissionRepository();
            public FakeJudgeProblemRepository Problems = new FakeJudgeProblemRepository();
            public FakeCodeRunner Runner = new FakeCodeRunner();
            public FakeJudgeUnitOfWork Uow = new FakeJudgeUnitOfWork();
            public Submission Submission;
            public Problem Problem;

            public JudgeService Service
            {
                get
                {
                    var parser = new FunctionSignatureParser();
                    var builder = new JudgeProgramBuilder(parser,
                        new IJudgeDriverStrategy[]
                        {
                            new PythonJudgeDriverStrategy(),
                            new CSharpJudgeDriverStrategy(),
                            new CppJudgeDriverStrategy()
                        });
                    return new JudgeService(Submissions, Problems, Runner, builder, parser, Uow, new FakeJudgeClock());
                }
            }

            /// <summary>Default scripted behaviour: output of test N is "okN" unless overridden.</summary>
            public Harness EchoExpected()
            {
                Runner.Session.OnRun = (stdin, n, ct) => new RunResult(false, false, 0, "ok" + stdin.Substring(2) + "\n", false, 10);
                return this;
            }
        }

        private static Harness Arrange(SubmissionKind kind, Language language, string signature, params Spec[] tests)
        {
            var h = new Harness();
            var problem = Problem.Create("Inc", Slug.Create("inc"), "Add one.", Difficulty.Easy, signature, 1500, 128, DomainTestHelper.Now)
                .WithId(5);
            foreach (var t in tests)
                problem.AddTestCase(t.Input, t.Expected, t.Hidden, t.Order, DomainTestHelper.Now);

            var submission = Submission.Create(3, 5, language, kind, "def inc(x): return x + 1", DomainTestHelper.Now).WithId(11);
            submission.StartJudging();

            h.Problem = problem;
            h.Submission = submission;
            h.Problems.Stored = problem;
            h.Submissions.Stored = submission;
            h.EchoExpected();
            return h;
        }

        private static Harness ArrangeStandard(SubmissionKind kind)
        {
            return Arrange(kind, Language.Python, IncSignature, T(1, false), T(2, false), T(3, true), T(4, true));
        }

        // ---------- happy path ----------

        [Fact]
        public async Task Submit_AllTestsPass_IsAcceptedWithMaxRuntime()
        {
            var h = ArrangeStandard(SubmissionKind.Submit);
            var times = new[] { 30, 120, 70, 5 };
            h.Runner.Session.OnRun = (stdin, n, ct) => new RunResult(false, false, 0, "ok" + stdin.Substring(2) + "\n", false, times[n - 1]);

            await h.Service.JudgeAsync(11, CancellationToken.None);

            var s = h.Submission;
            Assert.Equal(SubmissionStatus.Completed, s.Status);
            Assert.Equal(Verdict.Accepted, s.Verdict);
            Assert.Equal(4, s.PassedTests);
            Assert.Equal(4, s.TotalTests);
            Assert.Equal(120, s.RuntimeMs);      // GĐ-12: max, not last or sum
            Assert.Null(s.FailedSampleOrder);
            Assert.Null(s.CompileOutput);
            Assert.Equal(FakeJudgeClock.Fixed, s.JudgedAt);
            Assert.Equal(1, h.Uow.SaveCount);
            Assert.Equal(1, h.Runner.Session.DisposeCount);
        }

        [Fact]
        public async Task Submit_StartsSessionWithProblemLimitsAndLanguage()
        {
            var h = ArrangeStandard(SubmissionKind.Submit);

            await h.Service.JudgeAsync(11, CancellationToken.None);

            Assert.Equal(Language.Python, h.Runner.LastLanguage);
            Assert.Equal(1500, h.Runner.LastLimits.TimeLimitMs);
            Assert.Equal(128, h.Runner.LastLimits.MemoryLimitMb);
            Assert.Equal(JudgeTemplate.MaxOutputBytes, h.Runner.LastLimits.MaxOutputBytes);
            Assert.Contains("def inc(x): return x + 1", h.Runner.LastSource);   // user code is part of the program
        }

        [Fact]
        public async Task Submit_RunsTestsInOrder_EvenWhenAddedOutOfOrder()
        {
            var h = Arrange(SubmissionKind.Submit, Language.Python, IncSignature, T(3, true), T(1, false), T(4, true), T(2, false));

            await h.Service.JudgeAsync(11, CancellationToken.None);

            Assert.Equal(new[] { "in1", "in2", "in3", "in4" }, h.Runner.Session.Inputs.ToArray());
        }

        // ---------- BR-12 / BR-11 ----------

        [Fact]
        public async Task Submit_WrongOnSecondSampleTest_StopsAndReportsFailedSampleOrder()
        {
            var h = ArrangeStandard(SubmissionKind.Submit);
            h.Runner.Session.OnRun = (stdin, n, ct) =>
                new RunResult(false, false, 0, (n == 2 ? "wrong" : "ok" + stdin.Substring(2)) + "\n", false, 10 * n);

            await h.Service.JudgeAsync(11, CancellationToken.None);

            Assert.Equal(Verdict.WrongAnswer, h.Submission.Verdict);
            Assert.Equal(1, h.Submission.PassedTests);
            Assert.Equal(4, h.Submission.TotalTests);
            Assert.Equal(2, h.Submission.FailedSampleOrder);
            Assert.Equal(20, h.Submission.RuntimeMs);
            Assert.Equal(2, h.Runner.Session.Inputs.Count);   // stopped at the first failing test
            Assert.Equal(1, h.Runner.Session.DisposeCount);
        }

        [Fact]
        public async Task Submit_WrongOnHiddenTest_FailedSampleOrderIsNull()
        {
            var h = ArrangeStandard(SubmissionKind.Submit);
            h.Runner.Session.OnRun = (stdin, n, ct) =>
                new RunResult(false, false, 0, (n == 3 ? "wrong" : "ok" + stdin.Substring(2)) + "\n", false, 10);

            await h.Service.JudgeAsync(11, CancellationToken.None);

            Assert.Equal(Verdict.WrongAnswer, h.Submission.Verdict);
            Assert.Equal(2, h.Submission.PassedTests);
            Assert.Equal(4, h.Submission.TotalTests);
            Assert.Null(h.Submission.FailedSampleOrder);
            Assert.Equal(3, h.Runner.Session.Inputs.Count);
        }

        [Fact]
        public async Task Submit_FirstTestTimesOut_IsTleWithZeroPassed()
        {
            var h = ArrangeStandard(SubmissionKind.Submit);
            h.Runner.Session.OnRun = (stdin, n, ct) => new RunResult(true, false, -1, "", false, 1500);

            await h.Service.JudgeAsync(11, CancellationToken.None);

            Assert.Equal(Verdict.TimeLimitExceeded, h.Submission.Verdict);
            Assert.Equal(0, h.Submission.PassedTests);
            Assert.Equal(1, h.Submission.FailedSampleOrder);
            Assert.Equal(1500, h.Submission.RuntimeMs);
            Assert.Single(h.Runner.Session.Inputs);
        }

        [Theory]
        [InlineData(false, 1, Verdict.RuntimeError)]
        [InlineData(true, 137, Verdict.MemoryLimitExceeded)]
        public async Task Submit_NonZeroExit_IsReOrMle(bool oom, int exit, Verdict expected)
        {
            var h = ArrangeStandard(SubmissionKind.Submit);
            h.Runner.Session.OnRun = (stdin, n, ct) => new RunResult(false, oom, exit, "", false, 8);

            await h.Service.JudgeAsync(11, CancellationToken.None);

            Assert.Equal(expected, h.Submission.Verdict);
        }

        // ---------- compile error ----------

        [Fact]
        public async Task CompileError_StoresOutputAndNeverRunsTests()
        {
            var h = ArrangeStandard(SubmissionKind.Submit);
            h.Runner.Session.Compile = new CompileResult(false, "error CS1002: ; expected");

            await h.Service.JudgeAsync(11, CancellationToken.None);

            Assert.Equal(Verdict.CompilationError, h.Submission.Verdict);
            Assert.Equal(0, h.Submission.PassedTests);
            Assert.Equal(4, h.Submission.TotalTests);
            Assert.Null(h.Submission.RuntimeMs);
            Assert.Null(h.Submission.FailedSampleOrder);
            Assert.Equal("error CS1002: ; expected", h.Submission.CompileOutput);
            Assert.Empty(h.Runner.Session.Inputs);
            Assert.Equal(1, h.Runner.Session.CompileCalls);
            Assert.Equal(1, h.Runner.Session.DisposeCount);
            Assert.Equal(1, h.Uow.SaveCount);
        }

        [Fact]
        public async Task CompileError_OnRun_TotalIsSampleCount()
        {
            var h = ArrangeStandard(SubmissionKind.Run);
            h.Runner.Session.Compile = new CompileResult(false, "boom");

            await h.Service.JudgeAsync(11, CancellationToken.None);

            Assert.Equal(Verdict.CompilationError, h.Submission.Verdict);
            Assert.Equal(2, h.Submission.TotalTests);
        }

        // ---------- F-22 Run vs Submit ----------

        [Fact]
        public async Task Run_UsesSampleTestsOnly()
        {
            var h = ArrangeStandard(SubmissionKind.Run);

            await h.Service.JudgeAsync(11, CancellationToken.None);

            Assert.Equal(new[] { "in1", "in2" }, h.Runner.Session.Inputs.ToArray());
            Assert.Equal(Verdict.Accepted, h.Submission.Verdict);
            Assert.Equal(2, h.Submission.PassedTests);
            Assert.Equal(2, h.Submission.TotalTests);
        }

        [Fact]
        public async Task Run_WrongOnSample_ReportsFailedSampleOrder()
        {
            var h = ArrangeStandard(SubmissionKind.Run);
            h.Runner.Session.OnRun = (stdin, n, ct) => new RunResult(false, false, 0, "nope\n", false, 4);

            await h.Service.JudgeAsync(11, CancellationToken.None);

            Assert.Equal(Verdict.WrongAnswer, h.Submission.Verdict);
            Assert.Equal(1, h.Submission.FailedSampleOrder);
        }

        [Fact]
        public async Task Run_WithOnlyHiddenTests_IsInternalError()
        {
            var h = Arrange(SubmissionKind.Run, Language.Python, IncSignature, T(1, true), T(2, true));

            await h.Service.JudgeAsync(11, CancellationToken.None);

            AssertInternalError(h.Submission);
            Assert.Equal(0, h.Runner.StartCalls);
        }

        // ---------- BR-10 domain event ----------

        [Fact]
        public async Task Submit_RaisesSubmissionJudgedEvent()
        {
            var h = ArrangeStandard(SubmissionKind.Submit);

            await h.Service.JudgeAsync(11, CancellationToken.None);

            var ev = Assert.Single(h.Submission.DomainEvents.OfType<SubmissionJudgedEvent>());
            Assert.Equal(11, ev.SubmissionId);
            Assert.Equal(3, ev.UserId);
            Assert.Equal(5, ev.ProblemId);
            Assert.Equal(Verdict.Accepted, ev.Verdict);
        }

        [Fact]
        public async Task Run_DoesNotRaiseSubmissionJudgedEvent()
        {
            var h = ArrangeStandard(SubmissionKind.Run);

            await h.Service.JudgeAsync(11, CancellationToken.None);

            Assert.Equal(SubmissionStatus.Completed, h.Submission.Status);
            Assert.Empty(h.Submission.DomainEvents);
        }

        // ---------- NF-14 / BR-09 internal errors ----------

        private static void AssertInternalError(Submission s)
        {
            Assert.Equal(SubmissionStatus.Completed, s.Status);
            Assert.Equal(Verdict.InternalError, s.Verdict);
            Assert.Equal(0, s.PassedTests);
            Assert.Equal(0, s.TotalTests);
            Assert.Null(s.RuntimeMs);
            Assert.Null(s.FailedSampleOrder);
            Assert.Null(s.CompileOutput);
        }

        [Fact]
        public async Task RunnerThrows_InternalError()
        {
            var h = ArrangeStandard(SubmissionKind.Submit);
            h.Runner.StartException = new InvalidOperationException("slot pool broken, secret path C:\\x");

            await h.Service.JudgeAsync(11, CancellationToken.None);

            AssertInternalError(h.Submission);
            Assert.Equal(1, h.Uow.SaveCount);
        }

        [Fact]
        public async Task RunnerNotSupported_InternalError()
        {
            var h = ArrangeStandard(SubmissionKind.Submit);
            h.Runner.StartException = new NotSupportedException("no toolchain");

            await h.Service.JudgeAsync(11, CancellationToken.None);

            AssertInternalError(h.Submission);
        }

        [Fact]
        public async Task SessionRunThrows_InternalError_AndSessionIsDisposed()
        {
            var h = ArrangeStandard(SubmissionKind.Submit);
            h.Runner.Session.OnRun = (stdin, n, ct) =>
            {
                if (n == 2) throw new InvalidOperationException("sandbox crashed");
                return new RunResult(false, false, 0, "ok" + stdin.Substring(2) + "\n", false, 3);
            };

            await h.Service.JudgeAsync(11, CancellationToken.None);

            AssertInternalError(h.Submission);
            Assert.Equal(1, h.Runner.Session.DisposeCount);
            Assert.Equal(1, h.Uow.SaveCount);
        }

        [Fact]
        public async Task SessionCompileThrows_InternalError_AndSessionIsDisposed()
        {
            var h = ArrangeStandard(SubmissionKind.Submit);
            h.Runner.Session.OnCompile = () => { throw new InvalidOperationException("compiler vanished"); };

            await h.Service.JudgeAsync(11, CancellationToken.None);

            AssertInternalError(h.Submission);
            Assert.Equal(1, h.Runner.Session.DisposeCount);
        }

        [Fact]
        public async Task RunnerThrowsOperationCanceled_NotCausedByToken_IsInternalError()
        {
            var h = ArrangeStandard(SubmissionKind.Submit);
            h.Runner.StartException = new OperationCanceledException("internal timeout");

            await h.Service.JudgeAsync(11, CancellationToken.None);

            AssertInternalError(h.Submission);
        }

        [Fact]
        public async Task SessionReturnsNullRunResult_InternalError()
        {
            var h = ArrangeStandard(SubmissionKind.Submit);
            h.Runner.Session.OnRun = (stdin, n, ct) => null;

            await h.Service.JudgeAsync(11, CancellationToken.None);

            AssertInternalError(h.Submission);
            Assert.Equal(1, h.Runner.Session.DisposeCount);
        }

        [Fact]
        public async Task CppSubmission_JudgesThroughDriverAndRunner()
        {
            var h = Arrange(SubmissionKind.Submit, Language.Cpp, IncSignature, T(1, false), T(2, true));

            await h.Service.JudgeAsync(11, CancellationToken.None);

            Assert.Equal(Verdict.Accepted, h.Submission.Verdict);
            Assert.Equal(Language.Cpp, h.Runner.LastLanguage);
            Assert.Contains("Solution().inc(", h.Runner.LastSource);
        }

        [Fact]
        public async Task UnsupportedLanguage_NoDriver_InternalErrorWithoutStartingRunner()
        {
            var h = Arrange(SubmissionKind.Submit, Language.Cpp, IncSignature, T(1, false), T(2, true));
            var parser = new FunctionSignatureParser();
            var builderWithoutCpp = new JudgeProgramBuilder(parser, new IJudgeDriverStrategy[0]);
            var service = new JudgeService(h.Submissions, h.Problems, h.Runner, builderWithoutCpp, parser, h.Uow, new FakeJudgeClock());

            await service.JudgeAsync(11, CancellationToken.None);

            AssertInternalError(h.Submission);
            Assert.Equal(0, h.Runner.StartCalls);
            Assert.Equal(1, h.Uow.SaveCount);
        }

        [Theory]
        [InlineData("not json")]
        [InlineData("{}")]
        [InlineData("{\"name\":\"f\",\"params\":[],\"returns\":\"int\"}")]
        public async Task InvalidSignature_InternalError(string signature)
        {
            var h = Arrange(SubmissionKind.Submit, Language.Python, signature, T(1, false), T(2, true));

            await h.Service.JudgeAsync(11, CancellationToken.None);

            AssertInternalError(h.Submission);
            Assert.Equal(0, h.Runner.StartCalls);
        }

        [Fact]
        public async Task ProblemWithoutTests_InternalError()
        {
            var h = Arrange(SubmissionKind.Submit, Language.Python, IncSignature);

            await h.Service.JudgeAsync(11, CancellationToken.None);

            AssertInternalError(h.Submission);
            Assert.Equal(0, h.Runner.StartCalls);
        }

        [Fact]
        public async Task InconsistentResult_FallsBackToInternalError()
        {
            // A persisted sample test with an invalid Order (0) makes the judge report FailedSampleOrder = 0,
            // which Submission.Complete rejects (BR-09). The service must still finish the submission as IE 0/0.
            var h = Arrange(SubmissionKind.Submit, Language.Python, IncSignature, T(1, false), T(2, true));
            typeof(TestCase).GetProperty("Order", BindingFlags.Instance | BindingFlags.Public)
                .SetValue(h.Problem.TestCases.First(), 0, null);
            h.Runner.Session.OnRun = (stdin, n, ct) => new RunResult(false, false, 0, "wrong\n", false, 9);

            await h.Service.JudgeAsync(11, CancellationToken.None);

            AssertInternalError(h.Submission);
            Assert.Equal(FakeJudgeClock.Fixed, h.Submission.JudgedAt);
            Assert.Equal(1, h.Uow.SaveCount);
            var ev = Assert.Single(h.Submission.DomainEvents.OfType<SubmissionJudgedEvent>());
            Assert.Equal(Verdict.InternalError, ev.Verdict);
        }

        // ---------- cancellation ----------

        [Fact]
        public async Task CancelledBeforeStart_Throws_NoCompleteNoSave()
        {
            var h = ArrangeStandard(SubmissionKind.Submit);
            var cts = new CancellationTokenSource();
            cts.Cancel();

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => h.Service.JudgeAsync(11, cts.Token));

            Assert.Equal(SubmissionStatus.Running, h.Submission.Status);
            Assert.Equal(0, h.Uow.SaveCount);
            Assert.Equal(0, h.Submissions.GetCalls);
        }

        [Fact]
        public async Task CancelledWhileRunning_Throws_NoCompleteNoSave_SessionDisposed()
        {
            var h = ArrangeStandard(SubmissionKind.Submit);
            var cts = new CancellationTokenSource();
            h.Runner.Session.OnRun = (stdin, n, ct) =>
            {
                cts.Cancel();
                ct.ThrowIfCancellationRequested();
                return null;
            };

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => h.Service.JudgeAsync(11, cts.Token));

            Assert.Equal(SubmissionStatus.Running, h.Submission.Status);
            Assert.Empty(h.Submission.DomainEvents);
            Assert.Equal(0, h.Uow.SaveCount);
            Assert.Equal(1, h.Runner.Session.DisposeCount);
        }

        [Fact]
        public async Task CancelledBetweenTests_Throws_NoCompleteNoSave()
        {
            var h = ArrangeStandard(SubmissionKind.Submit);
            var cts = new CancellationTokenSource();
            h.Runner.Session.OnRun = (stdin, n, ct) =>
            {
                cts.Cancel();   // template checks ct before the next test
                return new RunResult(false, false, 0, "ok" + stdin.Substring(2) + "\n", false, 1);
            };

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => h.Service.JudgeAsync(11, cts.Token));

            Assert.Equal(SubmissionStatus.Running, h.Submission.Status);
            Assert.Equal(0, h.Uow.SaveCount);
            Assert.Single(h.Runner.Session.Inputs);
        }

        // ---------- guard clauses ----------

        [Fact]
        public async Task SubmissionNotFound_DoesNothing()
        {
            var h = ArrangeStandard(SubmissionKind.Submit);
            h.Submissions.Stored = null;

            await h.Service.JudgeAsync(404, CancellationToken.None);

            Assert.Equal(0, h.Uow.SaveCount);
            Assert.Equal(0, h.Problems.GetCalls);
            Assert.Equal(0, h.Runner.StartCalls);
        }

        [Fact]
        public async Task SubmissionStillPending_DoesNothing()
        {
            var h = ArrangeStandard(SubmissionKind.Submit);
            h.Submission.Requeue();

            await h.Service.JudgeAsync(11, CancellationToken.None);

            Assert.Equal(SubmissionStatus.Pending, h.Submission.Status);
            Assert.Equal(0, h.Uow.SaveCount);
            Assert.Equal(0, h.Runner.StartCalls);
        }

        [Fact]
        public async Task SubmissionAlreadyCompleted_IsNotJudgedTwice()
        {
            var h = ArrangeStandard(SubmissionKind.Submit);
            await h.Service.JudgeAsync(11, CancellationToken.None);
            var startCalls = h.Runner.StartCalls;

            await h.Service.JudgeAsync(11, CancellationToken.None);

            Assert.Equal(startCalls, h.Runner.StartCalls);
            Assert.Equal(1, h.Uow.SaveCount);
            Assert.Single(h.Submission.DomainEvents);
        }

        [Fact]
        public async Task ProblemNotFound_CompletesWithInternalError()
        {
            var h = ArrangeStandard(SubmissionKind.Submit);
            h.Problems.Stored = null;

            await h.Service.JudgeAsync(11, CancellationToken.None);

            AssertInternalError(h.Submission);
            Assert.Equal(FakeJudgeClock.Fixed, h.Submission.JudgedAt);
            Assert.Equal(1, h.Uow.SaveCount);
            Assert.Equal(0, h.Runner.StartCalls);
            var ev = Assert.Single(h.Submission.DomainEvents.OfType<SubmissionJudgedEvent>());
            Assert.Equal(Verdict.InternalError, ev.Verdict);
        }

        [Fact]
        public async Task RunnerThrowsTaskCanceled_NotCausedByToken_IsInternalError()
        {
            var h = ArrangeStandard(SubmissionKind.Submit);
            h.Runner.StartException = new TaskCanceledException("http-like timeout");

            await h.Service.JudgeAsync(11, CancellationToken.None);

            AssertInternalError(h.Submission);
            Assert.Equal(1, h.Uow.SaveCount);
        }

        // ---------- construction / factory / DI ----------

        [Fact]
        public void Constructor_NullDependencies_Throw()
        {
            var h = new Harness();
            var parser = new FunctionSignatureParser();
            var builder = new JudgeProgramBuilder(parser, new IJudgeDriverStrategy[] { new PythonJudgeDriverStrategy() });
            var clock = new FakeJudgeClock();

            Assert.Throws<ArgumentNullException>(() => new JudgeService(null, h.Problems, h.Runner, builder, parser, h.Uow, clock));
            Assert.Throws<ArgumentNullException>(() => new JudgeService(h.Submissions, null, h.Runner, builder, parser, h.Uow, clock));
            Assert.Throws<ArgumentNullException>(() => new JudgeService(h.Submissions, h.Problems, null, builder, parser, h.Uow, clock));
            Assert.Throws<ArgumentNullException>(() => new JudgeService(h.Submissions, h.Problems, h.Runner, null, parser, h.Uow, clock));
            Assert.Throws<ArgumentNullException>(() => new JudgeService(h.Submissions, h.Problems, h.Runner, builder, null, h.Uow, clock));
            Assert.Throws<ArgumentNullException>(() => new JudgeService(h.Submissions, h.Problems, h.Runner, builder, parser, null, clock));
            Assert.Throws<ArgumentNullException>(() => new JudgeService(h.Submissions, h.Problems, h.Runner, builder, parser, h.Uow, null));
        }

        [Fact]
        public void CreateTemplate_MapsKindToTemplate()
        {
            var service = new Harness().Service;

            Assert.IsType<SubmitJudge>(service.CreateTemplate(SubmissionKind.Submit));
            Assert.IsType<RunJudge>(service.CreateTemplate(SubmissionKind.Run));
            Assert.Throws<ArgumentOutOfRangeException>(() => service.CreateTemplate((SubmissionKind)99));
        }

        [Fact]
        public void AddJudgeService_RegistersScopedJudgeService()
        {
            var services = new ServiceCollection();
            services.AddJudgeService();

            var d = services.Single(x => x.ServiceType == typeof(IJudgeService));
            Assert.Equal(typeof(JudgeService), d.ImplementationType);
            Assert.Equal(ServiceLifetime.Scoped, d.Lifetime);
            Assert.Throws<ArgumentNullException>(() => JudgeServiceCollectionExtensions.AddJudgeService(null));
        }

        // ---------- JudgeOutcome factories ----------

        [Fact]
        public void JudgeOutcome_Factories_ProduceExpectedShapes()
        {
            var ac = JudgeOutcome.Accepted(3, 40);
            Assert.Equal(Verdict.Accepted, ac.Verdict);
            Assert.Equal(3, ac.PassedTests);
            Assert.Equal(3, ac.TotalTests);
            Assert.Equal(40, ac.RuntimeMs);

            var ce = JudgeOutcome.CompilationError(5, "msg");
            Assert.Equal(Verdict.CompilationError, ce.Verdict);
            Assert.Equal(0, ce.PassedTests);
            Assert.Equal(5, ce.TotalTests);
            Assert.Null(ce.RuntimeMs);
            Assert.Equal("msg", ce.CompileOutput);

            var ie = JudgeOutcome.InternalError("why");
            Assert.Equal(Verdict.InternalError, ie.Verdict);
            Assert.Equal(0, ie.TotalTests);
            Assert.Equal("why", ie.Diagnostic);
            Assert.Null(ie.CompileOutput);

            var wa = JudgeOutcome.Failed(Verdict.WrongAnswer, 1, 4, 7, 2);
            Assert.Equal(2, wa.FailedSampleOrder);
        }

        [Fact]
        public void JudgeOutcome_InvalidArguments_Throw()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => JudgeOutcome.Accepted(0, 1));
            Assert.Throws<ArgumentException>(() => JudgeOutcome.Failed(Verdict.Accepted, 0, 1, 1, null));
            Assert.Throws<ArgumentException>(() => JudgeOutcome.Failed(Verdict.InternalError, 0, 1, 1, null));
            Assert.Throws<ArgumentException>(() => JudgeOutcome.Failed(Verdict.CompilationError, 0, 1, 1, null));
        }
    }
}
