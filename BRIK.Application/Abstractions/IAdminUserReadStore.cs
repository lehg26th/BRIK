using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Admin;

namespace BRIK.Application.Abstractions
{
    /// <summary>
    /// Admin-only read store for listing user accounts with activity statistics (F-42).
    /// </summary>
    public interface IAdminUserReadStore
    {
        Task<IReadOnlyList<AdminUserListItemDto>> GetUsersAsync(CancellationToken cancellationToken);
    }
}
