using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Common;

namespace BRIK.Application.Admin
{
    public interface IAdminUserQueries
    {
        Task<Result<IReadOnlyList<AdminUserListItemDto>>> GetUsersAsync(CancellationToken cancellationToken);
    }
}
