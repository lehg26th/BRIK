using System;
using System.Threading;
using System.Threading.Tasks;
using BRIK.Domain.Entities;

namespace BRIK.Domain.Interfaces
{
    /// <summary>
    /// Write-side access to Submission. Ownership (IDOR) is checked by the service with
    /// Submission.IsOwnedBy + ICurrentUser, not here. History/statistics use read queries.
    /// </summary>
    public interface ISubmissionRepository
    {
        /// <summary>Tracked entity (RowVersion is the concurrency token).</summary>
        /// <returns>Null when not found.</returns>
        Task<Submission> GetByIdAsync(int id, CancellationToken cancellationToken);

        void Add(Submission submission);

        /// <summary>Rate limit: Run + Submit of <paramref name="userId"/> created at or after <paramref name="sinceUtc"/>.</summary>
        Task<int> CountSinceAsync(int userId, DateTime sinceUtc, CancellationToken cancellationToken);

        /// <summary>The user has an Accepted Submit (not Run) for the problem.</summary>
        Task<bool> HasAcceptedSubmitAsync(int userId, int problemId, CancellationToken cancellationToken);
    }
}
