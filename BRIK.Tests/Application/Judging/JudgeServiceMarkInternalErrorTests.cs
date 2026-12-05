using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Judging;
using BRIK.Application.Problems.Signatures;
using BRIK.Domain.Entities;
using BRIK.Domain.Enums;
using BRIK.Domain.Events;
using BRIK.Tests.TestUtilities;
using Xunit;

namespace BRIK.Tests.Application.Judging
{
    /// <summary>T29 / F-31: JudgeService.MarkInternalErrorAsync (worker failure policy), no process, no DB.</summary>
    public class JudgeServiceMarkInternalErrorTests
    {
        private static JudgeService NewService(FakeJudgeSubmissionRepository submissions, FakeJudgeUnitOfWork uow)
        {
            var parser = new FunctionSignatureParser();
            var builder = new JudgeProgramBuilder(parser,
                new IJudgeDriverStrategy[] { new PythonJudgeDriverStrategy(), new CSharpJudgeDriverStrategy() });
            return new JudgeService(submissions, new FakeJudgeProblemRepository(), new FakeCodeRunner(), builder, parser,
                                    uow, new FakeJudgeClock());
        }

        private static Submission NewSubmission(SubmissionKind kind, bool running)
        {
            var s = Submission.Create(3, 5, Language.Python, kind, "print(1)", DomainTestHelper.Now).WithId(11);
            if (running) s.StartJudging();
            return s;
        }

        [Theory]
        [InlineData(SubmissionKind.Submit)]
        [InlineData(SubmissionKind.Run)]
        public async Task MarkInternalError_WhenRunning_CompletesAsInternalErrorAndSaves(SubmissionKind kind)
        {
            var repo = new FakeJudgeSubmissionRepository { Stored = NewSubmission(kind, true) };
            var uow = new FakeJudgeUnitOfWork();

            await NewService(repo, uow).MarkInternalErrorAsync(11, CancellationToken.None);

            var s = repo.Stored;
            Assert.Equal(SubmissionStatus.Completed, s.Status);
            Assert.Equal(Verdict.InternalError, s.Verdict);
            Assert.Equal(0, s.PassedTests);
            Assert.Equal(0, s.TotalTests);
            Assert.Null(s.RuntimeMs);
            Assert.Null(s.FailedSampleOrder);
            Assert.Null(s.CompileOutput);
            Assert.Equal(FakeJudgeClock.Fixed, s.JudgedAt);
            Assert.Equal(1, uow.SaveCount);
        }

        [Fact]
        public async Task MarkInternalError_Submit_RaisesSubmissionJudgedEvent()
        {
            var repo = new FakeJudgeSubmissionRepository { Stored = NewSubmission(SubmissionKind.Submit, true) };

            await NewService(repo, new FakeJudgeUnitOfWork()).MarkInternalErrorAsync(11, CancellationToken.None);

            var ev = Assert.Single(repo.Stored.DomainEvents.OfType<SubmissionJudgedEvent>());
            Assert.Equal(Verdict.InternalError, ev.Verdict);
        }

        [Fact]
        public async Task MarkInternalError_Run_DoesNotRaiseEvent()
        {
            var repo = new FakeJudgeSubmissionRepository { Stored = NewSubmission(SubmissionKind.Run, true) };

            await NewService(repo, new FakeJudgeUnitOfWork()).MarkInternalErrorAsync(11, CancellationToken.None);

            Assert.Empty(repo.Stored.DomainEvents);
        }

        [Fact]
        public async Task MarkInternalError_WhenPending_DoesNothingAndDoesNotSave()
        {
            var repo = new FakeJudgeSubmissionRepository { Stored = NewSubmission(SubmissionKind.Submit, false) };
            var uow = new FakeJudgeUnitOfWork();

            await NewService(repo, uow).MarkInternalErrorAsync(11, CancellationToken.None);

            Assert.Equal(SubmissionStatus.Pending, repo.Stored.Status);
            Assert.Null(repo.Stored.Verdict);
            Assert.Equal(0, uow.SaveCount);
        }

        [Fact]
        public async Task MarkInternalError_WhenNotFound_DoesNotSave()
        {
            var repo = new FakeJudgeSubmissionRepository { Stored = null };
            var uow = new FakeJudgeUnitOfWork();

            await NewService(repo, uow).MarkInternalErrorAsync(404, CancellationToken.None);

            Assert.Equal(1, repo.GetCalls);
            Assert.Equal(0, uow.SaveCount);
        }

        [Fact]
        public async Task MarkInternalError_WhenAlreadyCompleted_KeepsVerdictAndDoesNotSave()
        {
            var s = NewSubmission(SubmissionKind.Submit, true);
            s.Complete(Verdict.Accepted, 2, 2, 15, null, null, DomainTestHelper.Now);
            var repo = new FakeJudgeSubmissionRepository { Stored = s };
            var uow = new FakeJudgeUnitOfWork();

            await NewService(repo, uow).MarkInternalErrorAsync(11, CancellationToken.None);

            Assert.Equal(Verdict.Accepted, s.Verdict);
            Assert.Equal(DomainTestHelper.Now, s.JudgedAt);
            Assert.Equal(0, uow.SaveCount);
        }

        [Fact]
        public async Task MarkInternalError_CalledTwice_SavesOnlyOnce()
        {
            var repo = new FakeJudgeSubmissionRepository { Stored = NewSubmission(SubmissionKind.Submit, true) };
            var uow = new FakeJudgeUnitOfWork();
            var service = NewService(repo, uow);

            await service.MarkInternalErrorAsync(11, CancellationToken.None);
            await service.MarkInternalErrorAsync(11, CancellationToken.None);

            Assert.Equal(Verdict.InternalError, repo.Stored.Verdict);
            Assert.Equal(1, uow.SaveCount);
            Assert.Single(repo.Stored.DomainEvents);
        }

        [Fact]
        public async Task MarkInternalError_CancelledToken_ThrowsWithoutLoading()
        {
            var repo = new FakeJudgeSubmissionRepository { Stored = NewSubmission(SubmissionKind.Submit, true) };
            var uow = new FakeJudgeUnitOfWork();
            var cts = new CancellationTokenSource();
            cts.Cancel();

            await Assert.ThrowsAnyAsync<OperationCanceledException>(
                () => NewService(repo, uow).MarkInternalErrorAsync(11, cts.Token));

            Assert.Equal(0, repo.GetCalls);
            Assert.Equal(0, uow.SaveCount);
        }
    }
}
