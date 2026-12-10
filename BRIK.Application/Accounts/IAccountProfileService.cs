using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Common;

namespace BRIK.Application.Accounts
{
    /// <summary>Self-service use cases of the signed-in user; always scoped to <see cref="Abstractions.ICurrentUser"/>.</summary>
    public interface IAccountProfileService
    {
        Task<Result<UserProfileDto>> GetCurrentProfileAsync(CancellationToken cancellationToken);

        Task<Result<AuthenticatedUserDto>> UpdateProfileAsync(UpdateProfileRequest request, CancellationToken cancellationToken);

        Task<Result> ChangePasswordAsync(ChangePasswordRequest request, CancellationToken cancellationToken);

        Task<ActiveUserStateDto> GetActiveUserStateAsync(int userId, CancellationToken cancellationToken);
    }
}
