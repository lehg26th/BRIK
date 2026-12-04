using System;
using BRIK.Domain.Enums;

namespace BRIK.Application.Judging
{
    /// <summary>
    /// Immutable result of one judge template run, mapped 1:1 onto <c>Submission.Complete(...)</c>.
    /// Never carries the input/expected output of a test (BR-12, BR-19). Consistency (BR-09) is enforced
    /// by the Domain; the factories only prevent obvious misuse.
    /// </summary>
    public sealed class JudgeOutcome
    {
        private JudgeOutcome(Verdict verdict, int passedTests, int totalTests, int? runtimeMs,
                             int? failedSampleOrder, string compileOutput, string diagnostic)
        {
            Verdict = verdict;
            PassedTests = passedTests;
            TotalTests = totalTests;
            RuntimeMs = runtimeMs;
            FailedSampleOrder = failedSampleOrder;
            CompileOutput = compileOutput;
            Diagnostic = diagnostic;
        }

        public Verdict Verdict { get; private set; }

        public int PassedTests { get; private set; }

        public int TotalTests { get; private set; }

        /// <summary>Max wall-clock time over the executed tests (GĐ-12); null for CE and IE.</summary>
        public int? RuntimeMs { get; private set; }

        /// <summary>Order of the first failing test only when it is a sample test; null for a hidden test (BR-12).</summary>
        public int? FailedSampleOrder { get; private set; }

        /// <summary>Compiler message for CE (already sanitized by the session); null otherwise.</summary>
        public string CompileOutput { get; private set; }

        /// <summary>
        /// Why the judge ended with InternalError. Server log only: never persisted or shown to the user.
        /// </summary>
        public string Diagnostic { get; private set; }

        /// <summary>Every selected test passed.</summary>
        public static JudgeOutcome Accepted(int totalTests, int runtimeMs)
        {
            if (totalTests <= 0) throw new ArgumentOutOfRangeException("totalTests", totalTests, "Accepted requires at least one test.");
            return new JudgeOutcome(Verdict.Accepted, totalTests, totalTests, runtimeMs, null, null, null);
        }

        /// <summary>Stopped at the first failing test (BR-12). <paramref name="verdict"/> is WA, TLE, MLE or RE.</summary>
        public static JudgeOutcome Failed(Verdict verdict, int passedTests, int totalTests, int runtimeMs, int? failedSampleOrder)
        {
            if (verdict != Verdict.WrongAnswer && verdict != Verdict.TimeLimitExceeded
                && verdict != Verdict.MemoryLimitExceeded && verdict != Verdict.RuntimeError)
            {
                throw new ArgumentException("Failed outcome requires WA, TLE, MLE or RE.", "verdict");
            }

            return new JudgeOutcome(verdict, passedTests, totalTests, runtimeMs, failedSampleOrder, null, null);
        }

        /// <summary>Compile step failed: no test was run (passed 0, no runtime, no failed test).</summary>
        public static JudgeOutcome CompilationError(int totalTests, string compileOutput)
        {
            return new JudgeOutcome(Verdict.CompilationError, 0, totalTests, null, null, compileOutput, null);
        }

        /// <summary>
        /// Judge failure, not the user's fault (NF-14, BR-09): 0/0, no runtime, no failed test, no compile output.
        /// <paramref name="diagnostic"/> is written to the server log only.
        /// </summary>
        public static JudgeOutcome InternalError(string diagnostic)
        {
            return new JudgeOutcome(Verdict.InternalError, 0, 0, null, null, null, diagnostic);
        }
    }
}
