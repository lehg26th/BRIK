using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Accounts;

namespace BRIK.Application.Abstractions
{
    /// <summary>
    /// Read-only persistence queries for the signed-in user's profile, personal statistics (F-06, F-33),
    /// and active session lock/role checks (F-09).
    /// </summary>
    public interface IAccountProfileReadStore
    {
        Task<UserProfileDto> GetProfileAsync(int userId, CancellationToken cancellationToken);

        Task<ActiveUserStateDto> GetActiveUserStateAsync(int userId, CancellationToken cancellationToken);
    }
}
