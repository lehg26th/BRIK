using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Admin;

namespace BRIK.Application.Abstractions
{
    public interface IAdminUserReadStore
    {
        Task<IReadOnlyList<AdminUserListItemDto>> GetUsersAsync(CancellationToken cancellationToken);
    }
}
