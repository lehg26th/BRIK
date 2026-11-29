using System.Threading;
using System.Threading.Tasks;
using BRIK.Domain.Entities;

namespace BRIK.Domain.Repositories
{
    /// <summary>
    /// Write-side access to Comment. Author/Admin checks (BR-16) are done by the Comment methods
    /// with ids from ICurrentUser. The comment thread of a problem is a read query.
    /// </summary>
    public interface ICommentRepository
    {
        /// <summary>Tracked entity, including soft-deleted comments (callers check IsDeleted).</summary>
        /// <returns>Null when not found.</returns>
        Task<Comment> GetByIdAsync(int id, CancellationToken cancellationToken);

        void Add(Comment comment);
    }
}
