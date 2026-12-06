using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Common;

namespace BRIK.Application.Admin
{
    /// <summary>Admin write-side use cases for creating and updating problems (F-17, UC-10, Q-31).</summary>
    public interface IAdminProblemService
    {
        Task<Result<int>> CreateAsync(SaveAdminProblemRequest request, CancellationToken cancellationToken);

        Task<Result> UpdateAsync(int id, SaveAdminProblemRequest request, CancellationToken cancellationToken);
    }
}
