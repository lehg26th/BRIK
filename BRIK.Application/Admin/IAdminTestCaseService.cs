using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Common;

namespace BRIK.Application.Admin
{
    /// <summary>Admin write-side use cases for adding, updating, and deleting test cases (F-19, UC-12, BR-17, BR-18, BR-25).</summary>
    public interface IAdminTestCaseService
    {
        Task<Result<int>> AddAsync(int problemId, SaveAdminTestCaseRequest request, CancellationToken cancellationToken);

        Task<Result> UpdateAsync(int problemId, int testCaseId, SaveAdminTestCaseRequest request, CancellationToken cancellationToken);

        Task<Result> DeleteAsync(int problemId, int testCaseId, CancellationToken cancellationToken);
    }
}
