using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace BRIK.Application.Judging
{
    /// <summary>
    /// Job queue of the JudgeWorker over the Submissions table (F-24, F-31). Every state change goes through
    /// the domain (<c>Submission.StartJudging</c> / <c>Submission.Requeue</c>), never through raw SQL.
    /// Scoped: use one short-lived scope per call. Registered by the worker composition root only.
    /// </summary>
    public interface IJudgeQueue
    {
        /// <summary>
        /// Claims up to <paramref name="max"/> Pending submissions in Id order (Pending → Running).
        /// Each claim is saved on its own and protected by RowVersion: a submission claimed by someone else
        /// in the meantime is skipped (NF-15). Returns the ids this caller now owns.
        /// </summary>
        Task<IReadOnlyList<int>> ClaimPendingAsync(int max, CancellationToken ct);

        /// <summary>Start-up recovery (F-31): every Running submission back to Pending. Returns how many were requeued.</summary>
        Task<int> RequeueRunningAsync(CancellationToken ct);

        /// <summary>
        /// Graceful shutdown: puts the given submissions back to Pending, only those still Running
        /// (already completed ones are left untouched). Returns how many were requeued.
        /// </summary>
        Task<int> RequeueAsync(IReadOnlyCollection<int> submissionIds, CancellationToken ct);
    }
}
