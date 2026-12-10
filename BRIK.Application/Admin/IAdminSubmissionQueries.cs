using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Common;

namespace BRIK.Application.Admin
{
    public interface IAdminSubmissionQueries
    {
        Task<Result<IReadOnlyList<AdminSubmissionListItemDto>>> GetSubmissionsAsync(
            int take,
            CancellationToken cancellationToken);
    }
}
