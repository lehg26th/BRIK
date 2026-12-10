using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Common;

namespace BRIK.Application.Admin
{
    public interface IAdminTagQueries
    {
        Task<Result<IReadOnlyList<AdminTagListItemDto>>> GetTagsAsync(CancellationToken cancellationToken);
    }
}
