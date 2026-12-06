using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Common;

namespace BRIK.Application.Admin
{
    /// <summary>Admin read-side use case for viewing all test cases of a problem (F-19, UC-12, BR-19).</summary>
    public interface IAdminTestCaseQueries
    {
        Task<Result<AdminProblemTestCasesDto>> GetByProblemIdAsync(int problemId, CancellationToken cancellationToken);
    }
}
