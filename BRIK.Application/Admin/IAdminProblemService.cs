using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Common;

namespace BRIK.Application.Admin
{
    public interface IAdminProblemService
    {
        Task<Result<int>> CreateAsync(SaveAdminProblemRequest request, CancellationToken cancellationToken);

        Task<Result> UpdateAsync(int id, SaveAdminProblemRequest request, CancellationToken cancellationToken);

        Task<Result> PublishAsync(int id, CancellationToken cancellationToken);

        Task<Result> ArchiveAsync(int id, CancellationToken cancellationToken);
    }
}
