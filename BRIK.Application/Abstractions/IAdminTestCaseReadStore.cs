using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Admin;

namespace BRIK.Application.Abstractions
{
    /// <summary>
    /// Admin-only read store for loading a problem's full test case list including hidden inputs/outputs (F-19, BR-19).
    /// Separated from public read stores so hidden test data cannot leak onto public pages.
    /// </summary>
    public interface IAdminTestCaseReadStore
    {
        /// <returns>Null when the problem does not exist.</returns>
        Task<AdminProblemTestCasesDto> GetProblemTestCasesAsync(int problemId, CancellationToken cancellationToken);
    }
}
