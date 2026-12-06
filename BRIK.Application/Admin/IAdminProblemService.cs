using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Common;

namespace BRIK.Application.Admin
{
    /// <summary>Admin write-side use cases for creating, updating, publishing, and archiving problems (F-17, F-18, UC-10, UC-11, Q-31).</summary>
    public interface IAdminProblemService
    {
        Task<Result<int>> CreateAsync(SaveAdminProblemRequest request, CancellationToken cancellationToken);

        Task<Result> UpdateAsync(int id, SaveAdminProblemRequest request, CancellationToken cancellationToken);

        Task<Result> PublishAsync(int id, CancellationToken cancellationToken);

        Task<Result> ArchiveAsync(int id, CancellationToken cancellationToken);
    }
}
