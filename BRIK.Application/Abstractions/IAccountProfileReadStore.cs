using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Accounts;

namespace BRIK.Application.Abstractions
{
    /// <summary>Read queries for the signed-in user's profile and personal statistics, plus the per-request lock/role check.</summary>
    public interface IAccountProfileReadStore
    {
        Task<UserProfileDto> GetProfileAsync(int userId, CancellationToken cancellationToken);

        Task<ActiveUserStateDto> GetActiveUserStateAsync(int userId, CancellationToken cancellationToken);
    }
}
