using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Admin;

namespace BRIK.Application.Abstractions
{
    /// <summary>Admin-only problem list and edit-form data; never exposes test cases.</summary>
    public interface IAdminProblemReadStore
    {
        Task<IReadOnlyList<AdminProblemListItemDto>> GetProblemsAsync(CancellationToken cancellationToken);

        Task<AdminProblemEditDto> GetForEditAsync(int id, CancellationToken cancellationToken);
    }
}
