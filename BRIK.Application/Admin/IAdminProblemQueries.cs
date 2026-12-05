using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Common;

namespace BRIK.Application.Admin
{
    /// <summary>Admin read-side use cases for listing and editing problems (F-16, F-17).</summary>
    public interface IAdminProblemQueries
    {
        Task<Result<IReadOnlyList<AdminProblemListItemDto>>> GetProblemsAsync(CancellationToken cancellationToken);

        Task<Result<AdminProblemEditDto>> GetForEditAsync(int id, CancellationToken cancellationToken);

        Task<Result<IReadOnlyList<AdminTagOptionDto>>> GetAvailableTagsAsync(CancellationToken cancellationToken);
    }
}
