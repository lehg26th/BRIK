using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Common;

namespace BRIK.Application.Accounts
{
    /// <summary>
    /// Account registration and authentication use cases (T18 / T21).
    /// </summary>
    public interface IAccountService
    {
        Task<Result<int>> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken);

        Task<Result<AuthenticatedUserDto>> LoginAsync(LoginRequest request, CancellationToken cancellationToken);
    }
}
