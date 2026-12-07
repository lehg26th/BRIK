using System;
using BRIK.Application.Submissions;
using BRIK.Domain.Enums;
using Xunit;

namespace BRIK.Tests.Application.Submissions
{
    public class RuntimePercentileTests
    {
        // AC1: others 120,130,150,80 vs 110 -> 3 slower of 4
        [Fact]
        public void FasterThanPercent_ThreeSlowerOfFour_Is75()
        {
            Assert.Equal(75.0, RuntimePercentile.Compute(3, 4));
        }

        // AC3: others 100,110,150,80 vs 110 -> only 150 is slower (equal does not count) -> 1 of 4
        [Fact]
        public void FasterThanPercent_OneSlowerOfFour_Is25()
        {
            Assert.Equal(25.0, RuntimePercentile.Compute(1, 4));
        }

        // AC4: nothing to compare with
        [Fact]
        public void FasterThanPercent_NoOthers_ReturnsNull()
        {
            Assert.Null(RuntimePercentile.Compute(0, 0));
        }

        [Fact]
        public void FasterThanPercent_NoneSlower_IsZero()
        {
            Assert.Equal(0.0, RuntimePercentile.Compute(0, 5));
        }

        [Fact]
        public void FasterThanPercent_AllSlower_Is100()
        {
            Assert.Equal(100.0, RuntimePercentile.Compute(5, 5));
        }

        [Fact]
        public void FasterThanPercent_TwoOfThree_RoundsTo66Point7()
        {
            Assert.Equal(66.7, RuntimePercentile.Compute(2, 3));
        }

        [Fact]
        public void FasterThanPercent_OneOfThree_RoundsTo33Point3()
        {
            Assert.Equal(33.3, RuntimePercentile.Compute(1, 3));
        }

        [Fact]
        public void FasterThanPercent_MidpointRoundsAwayFromZero()
        {
            // 1/16 = 6.25% -> AwayFromZero gives 6.3 (banker's rounding would give 6.2)
            Assert.Equal(6.3, RuntimePercentile.Compute(1, 16));
        }

        [Theory]
        [InlineData(-1, 5)]
        [InlineData(6, 5)]
        [InlineData(1, 0)]
        [InlineData(0, -1)]
        [InlineData(-1, -1)]
        public void FasterThanPercent_InvalidCounts_Throws(int slower, int others)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => RuntimePercentile.Compute(slower, others));
        }

        [Fact]
        public void IsEligible_CompletedAcceptedSubmitWithRuntime_IsTrue()
        {
            Assert.True(RuntimePercentile.IsEligible(
                SubmissionStatus.Completed, SubmissionKind.Submit, Verdict.Accepted, 110));
        }

        [Fact]
        public void IsEligible_ZeroRuntime_IsTrue()
        {
            Assert.True(RuntimePercentile.IsEligible(
                SubmissionStatus.Completed, SubmissionKind.Submit, Verdict.Accepted, 0));
        }

        [Fact]
        public void IsEligible_RunKind_IsFalse()
        {
            Assert.False(RuntimePercentile.IsEligible(
                SubmissionStatus.Completed, SubmissionKind.Run, Verdict.Accepted, 110));
        }

        [Theory]
        [InlineData(SubmissionStatus.Pending)]
        [InlineData(SubmissionStatus.Running)]
        public void IsEligible_NotCompleted_IsFalse(SubmissionStatus status)
        {
            Assert.False(RuntimePercentile.IsEligible(status, SubmissionKind.Submit, Verdict.Accepted, 110));
        }

        [Fact]
        public void IsEligible_NullVerdict_IsFalse()
        {
            Assert.False(RuntimePercentile.IsEligible(
                SubmissionStatus.Completed, SubmissionKind.Submit, null, 110));
        }

        [Fact]
        public void IsEligible_WrongAnswer_IsFalse()
        {
            Assert.False(RuntimePercentile.IsEligible(
                SubmissionStatus.Completed, SubmissionKind.Submit, Verdict.WrongAnswer, 110));
        }

        [Fact]
        public void IsEligible_NullRuntime_IsFalse()
        {
            Assert.False(RuntimePercentile.IsEligible(
                SubmissionStatus.Completed, SubmissionKind.Submit, Verdict.Accepted, null));
        }
    }
}
