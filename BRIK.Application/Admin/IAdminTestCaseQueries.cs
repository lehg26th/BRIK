using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Common;

namespace BRIK.Application.Admin
{
    public interface IAdminTestCaseQueries
    {
        Task<Result<AdminProblemTestCasesDto>> GetByProblemIdAsync(int problemId, CancellationToken cancellationToken);
    }
}
