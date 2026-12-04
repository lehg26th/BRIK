using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Common;

namespace BRIK.Application.Problems
{
    /// <summary>
    /// Read use case of the problem workspace page (UC-05): problem detail + starter code in C#, Python 3, C++.
    /// </summary>
    public interface IProblemWorkspaceQueries
    {
        /// <summary>
        /// Loads the workspace by slug. NotFound under the same rules as
        /// <see cref="IProblemQueries.GetBySlugAsync"/> (invalid/missing slug, unpublished for non-admins, GĐ-09).
        /// An invalid stored signature never fails the call: the workspace is returned with no starter code.
        /// </summary>
        Task<Result<ProblemWorkspaceDto>> GetBySlugAsync(string slug, CancellationToken cancellationToken);
    }
}
