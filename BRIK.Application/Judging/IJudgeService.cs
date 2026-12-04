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
    }
}
