using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Problems.Signatures;
using BRIK.Domain.Entities;
using BRIK.Domain.Enums;

namespace BRIK.Application.Judging
{
    /// <summary>
    /// TEMPLATE METHOD (NF-41): <see cref="JudgeAsync"/> fixes the judging algorithm of UC-07 / F-25 —
    /// parse signature → select tests → build program (F-24) → start sandbox → compile → run tests in
    /// Order → classify (BR-11) → stop at the first failing test (BR-12) → Accepted.
    /// The only step that differs between Run and Submit is which tests are judged: the hook
    /// <see cref="SelectTests"/> (F-22). Output comparison is NOT a hook: it is fixed by BR-23 / Q-32
    /// (<see cref="OutputComparer"/>).
    /// <para>
    /// Expected failures (bad signature, no driver for the language, no test selected) return
    /// <see cref="JudgeOutcome.InternalError"/>; unexpected exceptions propagate to <see cref="JudgeService"/>,
    /// which turns them into InternalError. The sandbox session is always disposed (slot released).
    /// </para>
    /// </summary>
    public abstract class JudgeTemplate
    {
        /// <summary>Captured stdout cap per test run (UC-07 step 5: 1 MiB).</summary>
        public const int MaxOutputBytes = 1024 * 1024;

        private readonly ICodeRunner _runner;
        private readonly IJudgeProgramBuilder _programBuilder;
        private readonly FunctionSignatureParser _signatureParser;

        protected JudgeTemplate(ICodeRunner runner, IJudgeProgramBuilder programBuilder, FunctionSignatureParser signatureParser)
        {
            if (runner == null) throw new ArgumentNullException("runner");
            if (programBuilder == null) throw new ArgumentNullException("programBuilder");
            if (signatureParser == null) throw new ArgumentNullException("signatureParser");

            _runner = runner;
            _programBuilder = programBuilder;
            _signatureParser = signatureParser;
        }

        /// <summary>
        /// The fixed algorithm (non-virtual on purpose: subclasses cannot change the order of the steps).
        /// Does not change <paramref name="submission"/>; the caller completes and saves it.
        /// </summary>
        public async Task<JudgeOutcome> JudgeAsync(Submission submission, Problem problem, CancellationToken ct)
        {
            if (submission == null) throw new ArgumentNullException("submission");
            if (problem == null) throw new ArgumentNullException("problem");

            // 1. Signature (return type drives the output comparison, Q-32).
            var signature = _signatureParser.Parse(problem.FunctionSignature);
            if (signature.IsFailure)
                return JudgeOutcome.InternalError("Function signature is invalid (" + signature.Error.Code + ").");

            // 2. Tests chosen by the hook, in Order.
            var tests = SelectOrderedTests(problem);
            if (tests.Count == 0)
                return JudgeOutcome.InternalError("No test case selected for " + submission.Kind + ".");

            // 3. User code + generated driver (F-24).
            var program = _programBuilder.Build(signature.Value, submission.SourceCode, submission.Language);
            if (program.IsFailure)
                return JudgeOutcome.InternalError("Judge program could not be built (" + program.Error.Code + ").");

            // 4. Sandbox session, always disposed (slot released).
            var limits = new SandboxLimits(problem.TimeLimitMs, problem.MemoryLimitMb, MaxOutputBytes);
            using (var session = await _runner.StartAsync(submission.Language, program.Value, limits, ct).ConfigureAwait(false))
            {
                if (session == null) throw new InvalidOperationException("Code runner returned no sandbox session.");

                // 5. Compile; failure = CE, no test is run.
                var compile = await session.CompileAsync(ct).ConfigureAwait(false);
                if (compile == null) throw new InvalidOperationException("Sandbox session returned no compile result.");
                if (!compile.Success) return JudgeOutcome.CompilationError(tests.Count, compile.Message);

                // 6. Run the tests, stop at the first failure (BR-11, BR-12).
                return await RunTestsAsync(session, tests, signature.Value.ReturnType, ct).ConfigureAwait(false);
            }
        }

        /// <summary>Hook result without nulls, sorted by <see cref="TestCase.Order"/>.</summary>
        private List<TestCase> SelectOrderedTests(Problem problem)
        {
            return (SelectTests(problem) ?? Enumerable.Empty<TestCase>())
                .Where(t => t != null)
                .OrderBy(t => t.Order)
                .ToList();
        }

        /// <summary>Runs <paramref name="tests"/> in order; Accepted, or Failed at the first failing test.</summary>
        private static async Task<JudgeOutcome> RunTestsAsync(ISandboxSession session, IList<TestCase> tests,
                                                              SignatureType returnType, CancellationToken ct)
        {
            var passed = 0;
            var maxTimeMs = 0;
            foreach (var test in tests)
            {
                ct.ThrowIfCancellationRequested();

                var run = await session.RunAsync(test.Input, ct).ConfigureAwait(false);
                if (run == null) throw new InvalidOperationException("Sandbox session returned no run result.");

                maxTimeMs = Math.Max(maxTimeMs, run.TimeMs);

                // N1: the process could not start (host problem) → IE for the whole submission, even when earlier
                // tests passed; never RE. TLE and the MLE heuristic keep priority (the process did run).
                if (IsInfrastructureFailure(run))
                {
                    return JudgeOutcome.InternalError("Sandbox process failed to start: exit code "
                        + InfrastructureExitCodes.ToHex(run.ExitCode) + " at test " + (passed + 1) + "/" + tests.Count + ".");
                }

                var verdict = Classify(run, test.ExpectedOutput, returnType);
                if (verdict.HasValue)
                {
                    // BR-12: only a sample test may be reported; a hidden test reveals nothing.
                    var failedSampleOrder = test.IsHidden ? (int?)null : test.Order;
                    return JudgeOutcome.Failed(verdict.Value, passed, tests.Count, maxTimeMs, failedSampleOrder);
                }

                passed++;
            }

            return JudgeOutcome.Accepted(tests.Count, maxTimeMs);
        }

        /// <summary>
        /// Hook: the tests to judge (order does not matter, the template sorts by Order).
        /// Returning no test makes the judge end with InternalError.
        /// </summary>
        protected abstract IEnumerable<TestCase> SelectTests(Problem problem);

        /// <summary>Start-up failure of the host (see <see cref="InfrastructureExitCodes"/>), unless TLE/MLE applies.</summary>
        internal static bool IsInfrastructureFailure(RunResult run)
        {
            if (run == null) throw new ArgumentNullException("run");
            return !run.TimedOut && !run.OutOfMemory && InfrastructureExitCodes.IsInfrastructureFailure(run.ExitCode);
        }

        /// <summary>
        /// BR-11 for one test run (infrastructure exit codes are filtered out before, see
        /// <see cref="IsInfrastructureFailure"/>), in priority order: TLE → MLE (exit ≠ 0 and memory heuristic) → RE
        /// (exit ≠ 0) → WA (output truncated) → WA (output differs, BR-23 / Q-32). Null = test passed.
        /// </summary>
        internal static Verdict? Classify(RunResult run, string expected, SignatureType returnType)
        {
            if (run == null) throw new ArgumentNullException("run");

            if (run.TimedOut) return Verdict.TimeLimitExceeded;
            if (run.ExitCode != 0 && run.OutOfMemory) return Verdict.MemoryLimitExceeded;
            if (run.ExitCode != 0) return Verdict.RuntimeError;
            if (run.OutputTruncated) return Verdict.WrongAnswer;
            if (!OutputComparer.Matches(run.Stdout, expected, returnType)) return Verdict.WrongAnswer;
            return null;
        }
    }
}
