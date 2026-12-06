using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Admin;

namespace BRIK.Application.Abstractions
{
    /// <summary>
    /// Admin-only read store for listing submissions across all users (/Admin/Submissions.aspx, F-43).
    /// </summary>
    public interface IAdminSubmissionReadStore
    {
        Task<IReadOnlyList<AdminSubmissionListItemDto>> GetSubmissionsAsync(
            int take,
            CancellationToken cancellationToken);
    }
}
