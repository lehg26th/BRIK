using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Submissions;
using BRIK.Domain.Enums;

namespace BRIK.Application.Abstractions
{
    public interface ISubmissionReadStore
    {
        /// <param name="includeSourceCode">
        /// False for polling refreshes: the (potentially large) source code column is not read.
        /// </param>
        Task<SubmissionDetailDto> GetDetailByIdAsync(int id, bool includeSourceCode, CancellationToken cancellationToken);

        /// <summary>
        /// Counts, in a single query, the accepted Submit submissions of the same problem and language
        /// (excluding <paramref name="excludeSubmissionId"/>, with a runtime) and how many are strictly slower.
        /// </summary>
        Task<RuntimeRankCounts> CountAcceptedRuntimeRankAsync(
            int excludeSubmissionId,
            int problemId,
            Language language,
            int runtimeMs,
            CancellationToken cancellationToken);

        Task<IReadOnlyList<UserSubmissionItemDto>> GetUserSubmissionsAsync(
            int userId,
            int take,
            CancellationToken cancellationToken);
    }
}
