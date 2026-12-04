using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Common;

namespace BRIK.Application.Accounts
{
    /// <summary>
    /// Signed-in user self-service use cases: view own profile/statistics (F-06, F-33) and
    /// change own password (F-07). Always scoped to <see cref="Abstractions.ICurrentUser"/>.
    /// </summary>
    public interface IAccountProfileService
    {
        Task<Result<UserProfileDto>> GetCurrentProfileAsync(CancellationToken cancellationToken);

        Task<Result> ChangePasswordAsync(ChangePasswordRequest request, CancellationToken cancellationToken);

        Task<ActiveUserStateDto> GetActiveUserStateAsync(int userId, CancellationToken cancellationToken);
    }
}
