using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Common;

namespace BRIK.Application.Admin
{
    /// <summary>Admin read-side use case for listing tags (F-41).</summary>
    public interface IAdminTagQueries
    {
        Task<Result<IReadOnlyList<AdminTagListItemDto>>> GetTagsAsync(CancellationToken cancellationToken);
    }
}
