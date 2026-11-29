using System;
using System.Linq;
using BRIK.Domain.Common;
using BRIK.Domain.Entities;
using BRIK.Domain.Enums;
using BRIK.Domain.Events;
using BRIK.Tests.TestUtilities;
using Xunit;

namespace BRIK.Tests.Domain
{
    public class SubmissionTests
    {
        private static readonly DateTime T0 = DomainTestHelper.Now;
        private static readonly DateTime T1 = DomainTestHelper.Now.AddMinutes(1);

        private static Submission Pending(SubmissionKind kind = SubmissionKind.Submit)
        {
            return Submission.Create(5, 9, Language.Python, kind, "print(1)", T0).WithId(42);
        }

        private static Submission Running(SubmissionKind kind = SubmissionKind.Submit)
        {
            var s = Pending(kind);
            s.StartJudging();
            return s;
        }

        private static Submission Completed()
        {
            var s = Running();
            s.Complete(Verdict.Accepted, 3, 3, 10, null, null, T1);
            return s;
        }

        private static Submission InState(SubmissionStatus status)
        {
            switch (status)
            {
                case SubmissionStatus.Pending: return Pending();
                case SubmissionStatus.Running: return Running();
                default: return Completed();
            }
        }

        // ---- Create ----

        [Fact]
        public void Create_Valid_IsPendingWithNoResult()
        {
            var s = Pending();
            Assert.Equal(SubmissionStatus.Pending, s.Status);
            Assert.Null(s.Verdict);
            Assert.False(s.IsCompleted);
            Assert.False(s.IsAccepted);
            Assert.Equal(5, s.UserId);
            Assert.Equal(9, s.ProblemId);
            Assert.Equal(Language.Python, s.Language);
            Assert.Equal(T0, s.CreatedAt);
            Assert.Null(s.JudgedAt);
        }

        [Theory]
        [InlineData(0, 1)]
        [InlineData(-1, 1)]
        [InlineData(1, 0)]
        [InlineData(1, -3)]
        public void Create_NonPositiveIds_ThrowsInvalidValue(int userId, int problemId)
        {
            DomainTestHelper.AssertCode(DomainErrorCodes.InvalidValue,
                () => Submission.Create(userId, problemId, Language.Cpp, SubmissionKind.Run, "x", T0));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(4)]
        public void Create_UndefinedLanguage_ThrowsInvalidValue(int raw)
        {
            DomainTestHelper.AssertCode(DomainErrorCodes.InvalidValue,
                () => Submission.Create(1, 1, (Language)raw, SubmissionKind.Run, "x", T0));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(3)]
        public void Create_UndefinedKind_ThrowsInvalidValue(int raw)
        {
            DomainTestHelper.AssertCode(DomainErrorCodes.InvalidValue,
                () => Submission.Create(1, 1, Language.Cpp, (SubmissionKind)raw, "x", T0));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   \r\n\t")]
        public void Create_BlankCode_ThrowsRequired(string code)
        {
            DomainTestHelper.AssertCode(DomainErrorCodes.Required,
                () => Submission.Create(1, 1, Language.Cpp, SubmissionKind.Run, code, T0));
        }

        [Theory]
        [InlineData(1, true)]
        [InlineData(65535, true)]
        [InlineData(65536, true)]
        [InlineData(65537, false)]
        public void Create_SourceLengthBoundaries(int length, bool ok)
        {
            Action act = () => Submission.Create(1, 1, Language.Cpp, SubmissionKind.Run, new string('a', length), T0);
            if (ok) act(); else DomainTestHelper.AssertCode(DomainErrorCodes.TooLong, act);
        }

        [Fact]
        public void Create_KeepsSourceVerbatim()
        {
            var code = "  int x;\r\n";
            Assert.Equal(code, Submission.Create(1, 1, Language.Cpp, SubmissionKind.Run, code, T0).SourceCode);
        }

        [Theory]
        [InlineData(SubmissionKind.Submit, true)]
        [InlineData(SubmissionKind.Run, false)]
        public void CountsTowardStatistics_OnlyForSubmit(SubmissionKind kind, bool expected)
        {
            Assert.Equal(expected, Pending(kind).CountsTowardStatistics);
        }

        // ---- State machine BR-08 ----

        [Theory]
        [InlineData(SubmissionStatus.Pending, true)]
        [InlineData(SubmissionStatus.Running, false)]
        [InlineData(SubmissionStatus.Completed, false)]
        public void StartJudging_FromEachState(SubmissionStatus from, bool valid)
        {
            var s = InState(from);
            if (valid)
            {
                s.StartJudging();
                Assert.Equal(SubmissionStatus.Running, s.Status);
            }
            else
            {
                DomainTestHelper.AssertCode(DomainErrorCodes.SubmissionInvalidTransition, () => s.StartJudging());
                Assert.Equal(from, s.Status);
            }
        }

        [Theory]
        [InlineData(SubmissionStatus.Pending, false)]
        [InlineData(SubmissionStatus.Running, true)]
        [InlineData(SubmissionStatus.Completed, false)]
        public void Requeue_FromEachState(SubmissionStatus from, bool valid)
        {
            var s = InState(from);
            if (valid)
            {
                s.Requeue();
                Assert.Equal(SubmissionStatus.Pending, s.Status);
            }
            else
            {
                DomainTestHelper.AssertCode(DomainErrorCodes.SubmissionInvalidTransition, () => s.Requeue());
                Assert.Equal(from, s.Status);
            }
        }

        [Theory]
        [InlineData(SubmissionStatus.Pending, false)]
        [InlineData(SubmissionStatus.Running, true)]
        [InlineData(SubmissionStatus.Completed, false)]
        public void Complete_FromEachState(SubmissionStatus from, bool valid)
        {
            var s = InState(from);
            Action act = () => s.Complete(Verdict.WrongAnswer, 0, 3, 5, 1, null, T1);
            if (valid)
            {
                act();
                Assert.Equal(SubmissionStatus.Completed, s.Status);
            }
            else
            {
                DomainTestHelper.AssertCode(DomainErrorCodes.SubmissionInvalidTransition, act);
                Assert.Equal(from, s.Status);
            }
        }

        [Fact]
        public void Complete_AlreadyCompleted_DoesNotChangeResult()
        {
            var s = Completed();
            DomainTestHelper.AssertCode(DomainErrorCodes.SubmissionInvalidTransition,
                () => s.Complete(Verdict.WrongAnswer, 0, 3, 5, 1, null, T1));
            Assert.Equal(Verdict.Accepted, s.Verdict);
        }

        [Fact]
        public void RequeueThenStartAgain_IsAllowed()
        {
            var s = Running();
            s.Requeue();
            s.StartJudging();
            Assert.Equal(SubmissionStatus.Running, s.Status);
        }

        // ---- Complete: BR-09 / BR-12 ----

        [Fact]
        public void Complete_Accepted_StoresResult()
        {
            var s = Running();
            s.Complete(Verdict.Accepted, 5, 5, 120, null, null, T1);
            Assert.True(s.IsCompleted);
            Assert.True(s.IsAccepted);
            Assert.Equal(5, s.PassedTests);
            Assert.Equal(5, s.TotalTests);
            Assert.Equal(120, s.RuntimeMs);
            Assert.Equal(T1, s.JudgedAt);
        }

        [Theory]
        [InlineData(0, 0)]   // total 0
        [InlineData(2, 3)]   // not all passed
        [InlineData(0, 3)]
        public void Complete_AcceptedWithoutAllPassed_ThrowsInvalidResult(int passed, int total)
        {
            var s = Running();
            DomainTestHelper.AssertCode(DomainErrorCodes.SubmissionInvalidResult,
                () => s.Complete(Verdict.Accepted, passed, total, 1, null, null, T1));
            Assert.Equal(SubmissionStatus.Running, s.Status);
        }

        [Fact]
        public void Complete_AcceptedWithFailedSampleOrder_ThrowsInvalidResult()
        {
            DomainTestHelper.AssertCode(DomainErrorCodes.SubmissionInvalidResult,
                () => Running().Complete(Verdict.Accepted, 3, 3, 1, 1, null, T1));
        }

        [Theory]
        [InlineData(Verdict.WrongAnswer)]
        [InlineData(Verdict.TimeLimitExceeded)]
        [InlineData(Verdict.MemoryLimitExceeded)]
        [InlineData(Verdict.RuntimeError)]
        public void Complete_FailingVerdictWithPassedLessThanTotal_Succeeds(Verdict v)
        {
            var s = Running();
            s.Complete(v, 2, 3, 50, 3, null, T1);
            Assert.Equal(v, s.Verdict);
            Assert.False(s.IsAccepted);
            Assert.Equal(3, s.FailedSampleOrder);
        }

        [Theory]
        [InlineData(Verdict.WrongAnswer)]
        [InlineData(Verdict.TimeLimitExceeded)]
        [InlineData(Verdict.MemoryLimitExceeded)]
        [InlineData(Verdict.RuntimeError)]
        public void Complete_FailingVerdictWithAllPassed_ThrowsInvalidResult(Verdict v)
        {
            DomainTestHelper.AssertCode(DomainErrorCodes.SubmissionInvalidResult,
                () => Running().Complete(v, 3, 3, 1, null, null, T1));
        }

        [Fact]
        public void Complete_WrongAnswerWithZeroTotal_ThrowsInvalidResult()
        {
            DomainTestHelper.AssertCode(DomainErrorCodes.SubmissionInvalidResult,
                () => Running().Complete(Verdict.WrongAnswer, 0, 0, null, null, null, T1));
        }

        [Fact]
        public void Complete_WrongAnswerWithoutFailedSampleOrder_IsAllowed()
        {
            // Failing on a hidden test: order is not revealed (BR-12).
            var s = Running();
            s.Complete(Verdict.WrongAnswer, 1, 3, 5, null, null, T1);
            Assert.Null(s.FailedSampleOrder);
        }

        [Fact]
        public void Complete_CompilationError_ZeroPassedNoFailedOrder_Succeeds()
        {
            var s = Running();
            s.Complete(Verdict.CompilationError, 0, 3, null, null, "error CS1002", T1);
            Assert.Equal(Verdict.CompilationError, s.Verdict);
            Assert.Equal("error CS1002", s.CompileOutput);
        }

        [Fact]
        public void Complete_CompilationErrorWithPassedGreaterThanZero_ThrowsInvalidResult()
        {
            DomainTestHelper.AssertCode(DomainErrorCodes.SubmissionInvalidResult,
                () => Running().Complete(Verdict.CompilationError, 1, 3, null, null, "e", T1));
        }

        [Fact]
        public void Complete_CompilationErrorWithFailedSampleOrder_ThrowsInvalidResult()
        {
            DomainTestHelper.AssertCode(DomainErrorCodes.SubmissionInvalidResult,
                () => Running().Complete(Verdict.CompilationError, 0, 3, null, 1, "e", T1));
        }

        [Fact]
        public void Complete_InternalErrorWithFailedSampleOrder_ThrowsInvalidResult()
        {
            DomainTestHelper.AssertCode(DomainErrorCodes.SubmissionInvalidResult,
                () => Running().Complete(Verdict.InternalError, 0, 3, null, 1, null, T1));
        }

        [Theory]
        [InlineData(0, 0)]
        [InlineData(1, 3)]
        [InlineData(3, 3)]
        public void Complete_InternalError_AllowsAnyConsistentCounts(int passed, int total)
        {
            var s = Running();
            s.Complete(Verdict.InternalError, passed, total, null, null, null, T1);
            Assert.Equal(Verdict.InternalError, s.Verdict);
        }

        [Theory]
        [InlineData(-1, 3)]
        [InlineData(0, -1)]
        [InlineData(4, 3)]
        public void Complete_InconsistentCounts_ThrowsInvalidResult(int passed, int total)
        {
            DomainTestHelper.AssertCode(DomainErrorCodes.SubmissionInvalidResult,
                () => Running().Complete(Verdict.InternalError, passed, total, null, null, null, T1));
        }

        [Fact]
        public void Complete_NegativeRuntime_ThrowsInvalidResult()
        {
            DomainTestHelper.AssertCode(DomainErrorCodes.SubmissionInvalidResult,
                () => Running().Complete(Verdict.WrongAnswer, 0, 3, -1, 1, null, T1));
        }

        [Fact]
        public void Complete_ZeroRuntime_IsAllowed()
        {
            var s = Running();
            s.Complete(Verdict.Accepted, 1, 1, 0, null, null, T1);
            Assert.Equal(0, s.RuntimeMs);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-2)]
        public void Complete_FailedSampleOrderBelowOne_ThrowsInvalidResult(int order)
        {
            DomainTestHelper.AssertCode(DomainErrorCodes.SubmissionInvalidResult,
                () => Running().Complete(Verdict.WrongAnswer, 0, 3, 1, order, null, T1));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(8)]
        public void Complete_UndefinedVerdict_ThrowsInvalidValue(int raw)
        {
            DomainTestHelper.AssertCode(DomainErrorCodes.InvalidValue,
                () => Running().Complete((Verdict)raw, 0, 3, 1, 1, null, T1));
        }

        [Fact]
        public void Complete_Invalid_LeavesSubmissionRunningAndWithoutEvents()
        {
            var s = Running();
            Assert.Throws<DomainException>(() => s.Complete(Verdict.Accepted, 1, 3, 1, null, null, T1));
            Assert.Equal(SubmissionStatus.Running, s.Status);
            Assert.Null(s.Verdict);
            Assert.Empty(s.DomainEvents);
        }

        // ---- CompileOutput truncation ----

        [Theory]
        [InlineData(3999, 3999)]
        [InlineData(4000, 4000)]
        [InlineData(4001, 4000)]
        [InlineData(10000, 4000)]
        public void Complete_CompileOutputIsTruncatedTo4000(int length, int expected)
        {
            var s = Running();
            s.Complete(Verdict.CompilationError, 0, 1, null, null, new string('e', length), T1);
            Assert.Equal(expected, s.CompileOutput.Length);
        }

        [Fact]
        public void Complete_NullCompileOutput_StaysNull()
        {
            var s = Running();
            s.Complete(Verdict.Accepted, 1, 1, 1, null, null, T1);
            Assert.Null(s.CompileOutput);
        }

        [Fact]
        public void Complete_TruncationAtSurrogatePair_DoesNotSplitPair()
        {
            var text = new string('a', 3999) + "\U0001F600"; // high surrogate at index 3999
            var s = Running();
            s.Complete(Verdict.CompilationError, 0, 1, null, null, text, T1);
            Assert.Equal(3999, s.CompileOutput.Length);
            Assert.False(char.IsHighSurrogate(s.CompileOutput[s.CompileOutput.Length - 1]));
        }

        // ---- Domain event BR-10 ----

        [Fact]
        public void Complete_Submit_RaisesJudgedEventWithData()
        {
            var s = Running(SubmissionKind.Submit);
            s.Complete(Verdict.Accepted, 2, 2, 1, null, null, T1);
            var evt = Assert.IsType<SubmissionJudgedEvent>(Assert.Single(s.DomainEvents));
            Assert.Equal(42, evt.SubmissionId);
            Assert.Equal(5, evt.UserId);
            Assert.Equal(9, evt.ProblemId);
            Assert.Equal(Verdict.Accepted, evt.Verdict);
            Assert.Equal(T1, evt.OccurredAt);
        }

        [Fact]
        public void Complete_Run_RaisesNoEvent()
        {
            var s = Running(SubmissionKind.Run);
            s.Complete(Verdict.Accepted, 2, 2, 1, null, null, T1);
            Assert.Empty(s.DomainEvents);
        }

        [Fact]
        public void ClearDomainEvents_RemovesRaisedEvents()
        {
            var s = Running();
            s.Complete(Verdict.Accepted, 2, 2, 1, null, null, T1);
            s.ClearDomainEvents();
            Assert.Empty(s.DomainEvents);
        }

        // ---- Ownership ----

        [Theory]
        [InlineData(5, true)]
        [InlineData(6, false)]
        [InlineData(0, false)]
        [InlineData(-5, false)]
        public void IsOwnedBy_Matrix(int userId, bool expected)
        {
            Assert.Equal(expected, Pending().IsOwnedBy(userId));
        }
    }
}
