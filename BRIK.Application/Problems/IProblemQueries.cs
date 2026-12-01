using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Common;

namespace BRIK.Application.Problems
{
    /// <summary>
    /// Public read-side use cases for listing and viewing problems (UC-04, UC-05, F-10 – F-13, F-20).
    /// </summary>
    public interface IProblemQueries
    {
        /// <summary>Searches published problems with pagination clamped to [1, 100] (NF-13).</summary>
        PagedResult<ProblemListItemDto> Search(ProblemFilter filter, int skip, int take);

        /// <summary>Asynchronous search of published problems with pagination clamped to [1, 100] (NF-13).</summary>
        Task<PagedResult<ProblemListItemDto>> SearchAsync(ProblemFilter filter, int skip, int take, CancellationToken cancellationToken);

        /// <summary>
        /// Gets problem details and sample test cases by slug (F-13, F-20).
        /// Returns NotFound when slug is invalid, missing, or unpublished for non-admins (GĐ-09).
        /// </summary>
        Task<Result<ProblemDetailDto>> GetBySlugAsync(string slug, CancellationToken cancellationToken);
    }
}
