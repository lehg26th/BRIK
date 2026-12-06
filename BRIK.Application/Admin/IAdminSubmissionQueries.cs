using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Common;

namespace BRIK.Application.Admin
{
    /// <summary>Admin read queries for inspecting all submissions across users (F-43).</summary>
    public interface IAdminSubmissionQueries
    {
        Task<Result<IReadOnlyList<AdminSubmissionListItemDto>>> GetSubmissionsAsync(
            int take,
            CancellationToken cancellationToken);
    }
}
