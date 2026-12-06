using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Common;

namespace BRIK.Application.Admin
{
    /// <summary>Admin read-side use case for listing user accounts (F-42).</summary>
    public interface IAdminUserQueries
    {
        Task<Result<IReadOnlyList<AdminUserListItemDto>>> GetUsersAsync(CancellationToken cancellationToken);
    }
}
