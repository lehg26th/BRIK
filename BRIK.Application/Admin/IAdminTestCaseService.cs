using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Common;

namespace BRIK.Application.Admin
{
    public interface IAdminTestCaseService
    {
        Task<Result<int>> AddAsync(int problemId, SaveAdminTestCaseRequest request, CancellationToken cancellationToken);

        Task<Result> UpdateAsync(int problemId, int testCaseId, SaveAdminTestCaseRequest request, CancellationToken cancellationToken);

        Task<Result> DeleteAsync(int problemId, int testCaseId, CancellationToken cancellationToken);
    }
}
