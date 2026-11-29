using System;
using System.Threading;
using System.Threading.Tasks;
using BRIK.Domain.Entities;

namespace BRIK.Domain.Repositories
{
    /// <summary>
    /// Write-side access to Submission. Ownership (IDOR, NF-24) is checked by the service with
    /// Submission.IsOwnedBy + ICurrentUser, not here. History/statistics use read queries.
    /// </summary>
    public interface ISubmissionRepository
    {
        /// <summary>Tracked entity (RowVersion is the concurrency token).</summary>
        /// <returns>Null when not found.</returns>
        Task<Submission> GetByIdAsync(int id, CancellationToken cancellationToken);

        void Add(Submission submission);

        /// <summary>BR-07: Run + Submit of <paramref name="userId"/> created at or after <paramref name="sinceUtc"/>.</summary>
        Task<int> CountSinceAsync(int userId, DateTime sinceUtc, CancellationToken cancellationToken);

        /// <summary>BR-14: the user has an Accepted Submit (not Run) for the problem.</summary>
        Task<bool> HasAcceptedSubmitAsync(int userId, int problemId, CancellationToken cancellationToken);
    }
}
