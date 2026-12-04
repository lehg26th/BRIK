using System;
using BRIK.Application.Judging;
using BRIK.Application.Problems.Signatures;
using BRIK.Domain.Enums;
using Xunit;

namespace BRIK.Tests.Application.Judging
{
    /// <summary>BR-11 verdict priority, BR-23 / Q-32 comparison as used by the judge template.</summary>
    public class JudgeTemplateClassifyTests
    {
        private static RunResult Run(bool timedOut = false, bool oom = false, int exit = 0,
                                     string stdout = "1\n", bool truncated = false, int timeMs = 5)
        {
            return new RunResult(timedOut, oom, exit, stdout, truncated, timeMs);
        }

        private static Verdict? Classify(RunResult run, string expected = "1", SignatureType type = SignatureType.Int)
        {
            return JudgeTemplate.Classify(run, expected, type);
        }

        [Fact]
        public void MaxOutputBytes_IsOneMebibyte()
        {
            Assert.Equal(1024 * 1024, JudgeTemplate.MaxOutputBytes);
        }

        [Fact]
        public void Classify_MatchingOutput_ReturnsNull()
        {
            Assert.Null(Classify(Run()));
        }

        [Fact]
        public void Classify_NullRun_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => JudgeTemplate.Classify(null, "1", SignatureType.Int));
        }

        [Fact]
        public void Classify_TimedOut_ReturnsTle()
        {
            Assert.Equal(Verdict.TimeLimitExceeded, Classify(Run(timedOut: true, exit: -1, stdout: "")));
        }

        [Fact]
        public void Classify_TimedOutEvenWhenOutputMatchesAndExitZero_ReturnsTle()
        {
            Assert.Equal(Verdict.TimeLimitExceeded, Classify(Run(timedOut: true)));
        }

        [Fact]
        public void Classify_TimedOutAndOutOfMemory_TleWinsOverMle()
        {
            Assert.Equal(Verdict.TimeLimitExceeded, Classify(Run(timedOut: true, oom: true, exit: 1)));
        }

        [Fact]
        public void Classify_NonZeroExitWithOutOfMemory_ReturnsMle()
        {
            Assert.Equal(Verdict.MemoryLimitExceeded, Classify(Run(oom: true, exit: 137)));
        }

        [Fact]
        public void Classify_OutOfMemoryButExitZero_IsNotMle()
        {
            Assert.Null(Classify(Run(oom: true, exit: 0)));
        }

        [Fact]
        public void Classify_OutOfMemoryButExitZeroAndWrongOutput_IsWa()
        {
            Assert.Equal(Verdict.WrongAnswer, Classify(Run(oom: true, exit: 0, stdout: "2\n")));
        }

        [Theory]
        [InlineData(1)]
        [InlineData(-1)]
        [InlineData(255)]
        public void Classify_NonZeroExit_ReturnsRe_EvenIfOutputMatches(int exit)
        {
            Assert.Equal(Verdict.RuntimeError, Classify(Run(exit: exit)));
        }

        [Fact]
        public void Classify_RuntimeErrorWinsOverTruncated()
        {
            Assert.Equal(Verdict.RuntimeError, Classify(Run(exit: 1, truncated: true)));
        }

        [Fact]
        public void Classify_TruncatedButOutputMatches_ReturnsWa()
        {
            Assert.Equal(Verdict.WrongAnswer, Classify(Run(stdout: "1\n", truncated: true)));
        }

        [Fact]
        public void Classify_DifferentOutput_ReturnsWa()
        {
            Assert.Equal(Verdict.WrongAnswer, Classify(Run(stdout: "2\n")));
        }

        [Fact]
        public void Classify_EmptyStdoutAgainstExpected_ReturnsWa()
        {
            Assert.Equal(Verdict.WrongAnswer, Classify(Run(stdout: "")));
        }

        [Fact]
        public void Classify_CrlfAndTrailingWhitespaceAreIgnored_Br23()
        {
            Assert.Null(Classify(Run(stdout: "[1,2]  \r\n\r\n"), "[1,2]", SignatureType.IntArray));
        }

        [Fact]
        public void Classify_DoubleWithinTolerance_Matches()
        {
            Assert.Null(Classify(Run(stdout: "1.0000001\n"), "1", SignatureType.Double));
        }

        [Fact]
        public void Classify_DoubleOutsideTolerance_ReturnsWa()
        {
            Assert.Equal(Verdict.WrongAnswer, Classify(Run(stdout: "1.001\n"), "1", SignatureType.Double));
        }

        [Fact]
        public void Classify_NonDoubleType_DoesNotApplyTolerance()
        {
            Assert.Equal(Verdict.WrongAnswer, Classify(Run(stdout: "1.0000001\n"), "1", SignatureType.String));
        }
    }
}
