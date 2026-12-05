using System.Threading;
using System.Threading.Tasks;

namespace BRIK.Application.Judging
{
    /// <summary>
    /// Judges ONE submission already claimed by the worker (Status = Running) and saves the result
    /// (UC-07, F-25). Called by the JudgeWorker only, one DI scope per job.
    /// </summary>
    public interface IJudgeService
    {
        /// <summary>
        /// Loads the submission and its problem, runs the judge template of its Kind, then
        /// <c>Submission.Complete(...)</c> + SaveChanges. Every judge failure ends as InternalError (NF-14, BR-09).
        /// Does nothing (logs only) when the submission is missing or not Running; a missing problem ends as InternalError.
        /// </summary>
        /// <exception cref="System.OperationCanceledException">
        /// <paramref name="ct"/> was cancelled: nothing is completed or saved, the worker requeues the job.
        /// </exception>
        /// <remarks>Errors of <c>IUnitOfWork.SaveChangesAsync</c> are rethrown (the worker handles them in a new scope).</remarks>
        Task JudgeAsync(int submissionId, CancellationToken ct);

        /// <summary>
        /// Fallback of the worker when <see cref="JudgeAsync"/> failed unexpectedly (NF-14): reloads the submission
        /// in a fresh scope and, only if it is still Running, completes it as InternalError 0/0 (BR-09) and saves.
        /// Completed, Pending or missing submissions are left untouched (logged only), so calling it twice is harmless.
        /// No exception detail is ever written to the submission.
        /// </summary>
        Task MarkInternalErrorAsync(int submissionId, CancellationToken ct);
    }
}
