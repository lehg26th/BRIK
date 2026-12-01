using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Common;

namespace BRIK.Application.Problems
{
    /// <summary>
    /// Read-only projection store implemented in Infrastructure (AsNoTracking + SQL projection).
    /// Separated from <see cref="BRIK.Domain.Interfaces.IProblemRepository"/> so public queries
    /// never load tracked aggregates or hidden test cases (BR-19).
    /// </summary>
    public interface IProblemReadStore
    {
        /// <summary>Synchronous paged search for Web Forms Model Binding SelectMethod (F-10, F-11, F-12).</summary>
        PagedResult<ProblemListItemDto> Search(ProblemFilter filter, int skip, int take, int? userId);

        /// <summary>Asynchronous paged search for async handlers and tests (F-10, F-11, F-12).</summary>
        Task<PagedResult<ProblemListItemDto>> SearchAsync(ProblemFilter filter, int skip, int take, int? userId, CancellationToken cancellationToken);

        /// <summary>
        /// Loads one problem by normalized slug with sample tests only (IsHidden = false, ordered by Order).
        /// Non-published problems are returned only when <paramref name="includeUnpublished"/> is true.
        /// </summary>
        Task<ProblemDetailDto> GetDetailBySlugAsync(string slug, bool includeUnpublished, CancellationToken cancellationToken);
    }
}
