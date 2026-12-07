using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Abstractions;
using BRIK.Application.Problems.Signatures;
using BRIK.Domain.Common;
using BRIK.Domain.Entities;
using BRIK.Domain.Enums;
using BRIK.Domain.Interfaces;

namespace BRIK.Application.Judging
{
    /// <summary>
    /// Coordinates the judging of one Running submission (UC-07): load → pick the template of its Kind
    /// (<see cref="SubmitJudge"/> / <see cref="RunJudge"/>) → <c>Submission.Complete</c> → SaveChanges.
    /// The verdict rules live in <see cref="JudgeTemplate"/>; this class owns the failure policy:
    /// <list type="bullet">
    /// <item>NF-14 / UC-07 E6: any exception while judging → InternalError (0/0), logged with Trace.</item>
    /// <item>BR-09 / UC-07 E7: <c>Complete</c> rejects the result → logged, then <c>Complete(InternalError, 0, 0, ...)</c>,
    /// so the submission never stays Running.</item>
    /// <item>Cancellation of <c>ct</c> is rethrown without completing or saving (the worker requeues the job).</item>
    /// </list>
    /// Logs never contain source code, test data or compiler output.
    /// </summary>
    public sealed class JudgeService : IJudgeService
    {
        private readonly ISubmissionRepository _submissions;
        private readonly IProblemRepository _problems;
        private readonly ICodeRunner _runner;
        private readonly IJudgeProgramBuilder _programBuilder;
        private readonly FunctionSignatureParser _signatureParser;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IClock _clock;

        public JudgeService(ISubmissionRepository submissions, IProblemRepository problems, ICodeRunner runner,
                            IJudgeProgramBuilder programBuilder, FunctionSignatureParser signatureParser,
                            IUnitOfWork unitOfWork, IClock clock)
        {
            if (submissions == null) throw new ArgumentNullException("submissions");
            if (problems == null) throw new ArgumentNullException("problems");
            if (runner == null) throw new ArgumentNullException("runner");
            if (programBuilder == null) throw new ArgumentNullException("programBuilder");
            if (signatureParser == null) throw new ArgumentNullException("signatureParser");
            if (unitOfWork == null) throw new ArgumentNullException("unitOfWork");
            if (clock == null) throw new ArgumentNullException("clock");

            _submissions = submissions;
            _problems = problems;
            _runner = runner;
            _programBuilder = programBuilder;
            _signatureParser = signatureParser;
            _unitOfWork = unitOfWork;
            _clock = clock;
        }

        public async Task JudgeAsync(int submissionId, CancellationToken ct)
        {
            var submission = await LoadRunningAsync(submissionId, "Judge", ct).ConfigureAwait(false);
            if (submission == null) return;

            // The judge only READS the aggregate (it needs the hidden tests too) and never changes Problem.
            // GetForUpdateAsync is the only loader of the full aggregate today; a read-only variant can come later.
            var problem = await _problems.GetForUpdateAsync(submission.ProblemId, ct).ConfigureAwait(false);

            JudgeOutcome outcome;
            if (problem == null)
            {
                // Completing as IE (instead of returning) keeps the job from staying Running and being requeued forever.
                outcome = JudgeOutcome.InternalError("ProblemId=" + submission.ProblemId + " not found.");
            }
            else
            {
                outcome = await RunTemplateAsync(submission, problem, ct).ConfigureAwait(false);
            }

            if (outcome.Verdict == Verdict.InternalError)
            {
                Trace.TraceError("Judge internal error: SubmissionId={0}. {1}", submissionId, outcome.Diagnostic);
            }

            Complete(submission, outcome);

            await _unitOfWork.SaveChangesAsync(ct).ConfigureAwait(false);

            // Worker log (N1): the saved verdict only — no source, test data or compiler output.
            Trace.TraceInformation("Judged SubmissionId={0}: Verdict={1}, Passed={2}/{3}, RuntimeMs={4}.",
                                   submissionId, submission.Verdict, submission.PassedTests, submission.TotalTests,
                                   submission.RuntimeMs);
        }

        public async Task MarkInternalErrorAsync(int submissionId, CancellationToken ct)
        {
            var submission = await LoadRunningAsync(submissionId, "Mark internal error", ct).ConfigureAwait(false);
            if (submission == null) return;

            CompleteAsInternalError(submission, _clock.UtcNow);
            await _unitOfWork.SaveChangesAsync(ct).ConfigureAwait(false);
            Trace.TraceWarning("SubmissionId={0} marked as InternalError after a worker failure.", submissionId);
        }

        /// <summary>Simple factory on Kind (KISS: two fixed variants, no DI registration needed).</summary>
        internal JudgeTemplate CreateTemplate(SubmissionKind kind)
        {
            switch (kind)
            {
                case SubmissionKind.Submit:
                    return new SubmitJudge(_runner, _programBuilder, _signatureParser);
                case SubmissionKind.Run:
                    return new RunJudge(_runner, _programBuilder, _signatureParser);
                default:
                    throw new ArgumentOutOfRangeException("kind", kind, "Unknown submission kind.");
            }
        }

        private async Task<JudgeOutcome> RunTemplateAsync(Submission submission, Problem problem, CancellationToken ct)
        {
            try
            {
                return await CreateTemplate(submission.Kind).JudgeAsync(submission, problem, ct).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;   // worker shutdown: no Complete, no Save; the job is requeued at next start
            }
            catch (Exception ex)
            {
                // NF-14: includes NotSupportedException (no toolchain) and timeouts not caused by ct.
                return JudgeOutcome.InternalError("Unexpected exception: " + ex);
            }
        }

        private void Complete(Submission submission, JudgeOutcome outcome)
        {
            var now = _clock.UtcNow;
            try
            {
                submission.Complete(outcome.Verdict, outcome.PassedTests, outcome.TotalTests, outcome.RuntimeMs,
                                    outcome.FailedSampleOrder, outcome.CompileOutput, now);
            }
            catch (DomainException ex)
            {
                // BR-09 / UC-07 E7: this combination is always valid for a Running submission.
                Trace.TraceError("Judge result rejected: SubmissionId={0}, Verdict={1}, Passed={2}/{3}, Code={4}: {5}",
                                 submission.Id, outcome.Verdict, outcome.PassedTests, outcome.TotalTests, ex.Code, ex.Message);
                CompleteAsInternalError(submission, now);
            }
        }

        /// <summary>
        /// Loads the submission; null (logged as "&lt;operation&gt; skipped") when it is missing or not Running,
        /// so neither the judge nor the IE fallback ever touches a Pending/Completed submission.
        /// </summary>
        private async Task<Submission> LoadRunningAsync(int submissionId, string operation, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();

            var submission = await _submissions.GetByIdAsync(submissionId, ct).ConfigureAwait(false);
            if (submission == null)
            {
                Trace.TraceWarning("{0} skipped: SubmissionId={1} not found.", operation, submissionId);
                return null;
            }

            if (submission.Status != SubmissionStatus.Running)
            {
                Trace.TraceWarning("{0} skipped: SubmissionId={1} is {2}, not Running.", operation, submissionId, submission.Status);
                return null;
            }

            return submission;
        }

        /// <summary>
        /// The single "IE 0/0" rule (BR-09 / NF-14): no tests counted, no failed sample, no compile output,
        /// so no exception detail ever reaches the user.
        /// </summary>
        private static void CompleteAsInternalError(Submission submission, DateTime now)
        {
            submission.Complete(Verdict.InternalError, 0, 0, null, null, null, now);
        }
    }
}
