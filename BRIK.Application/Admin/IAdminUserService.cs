using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Common;
using BRIK.Domain.Enums;

namespace BRIK.Application.Admin
{
    public interface IAdminUserService
    {
        Task<Result> SetLockAsync(int targetUserId, bool lockAccount, CancellationToken cancellationToken);

        Task<Result> TemporaryLockAsync(int targetUserId, int durationMinutes, CancellationToken cancellationToken);

        Task<Result> ChangeRoleAsync(int targetUserId, Role newRole, CancellationToken cancellationToken);
    }
}
