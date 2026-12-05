using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Admin;

namespace BRIK.Application.Abstractions
{
    /// <summary>
    /// Admin-only read store for listing all problems (F-16) and loading problem details for editing
    /// without exposing test cases (F-17, BR-19).
    /// </summary>
    public interface IAdminProblemReadStore
    {
        Task<IReadOnlyList<AdminProblemListItemDto>> GetProblemsAsync(CancellationToken cancellationToken);

        Task<AdminProblemEditDto> GetForEditAsync(int id, CancellationToken cancellationToken);
    }
}
