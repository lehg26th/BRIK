using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Common;

namespace BRIK.Application.Problems
{
    public interface IProblemQueries
    {
        /// <summary>Searches published problems; page size is clamped to [1, 100].</summary>
        PagedResult<ProblemListItemDto> Search(ProblemFilter filter, int skip, int take);

        /// <summary>Searches published problems asynchronously; page size is clamped to [1, 100].</summary>
        Task<PagedResult<ProblemListItemDto>> SearchAsync(ProblemFilter filter, int skip, int take, CancellationToken cancellationToken);

        /// <summary>
        /// Gets problem details and sample test cases by slug.
        /// Returns NotFound when slug is invalid, missing, or unpublished for non-admins.
        /// </summary>
        Task<Result<ProblemDetailDto>> GetBySlugAsync(string slug, CancellationToken cancellationToken);
    }
}
