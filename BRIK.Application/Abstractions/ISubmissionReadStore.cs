using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Submissions;

namespace BRIK.Application.Abstractions
{
    public interface ISubmissionReadStore
    {
        Task<SubmissionDetailDto> GetDetailByIdAsync(int id, CancellationToken cancellationToken);

        Task<IReadOnlyList<UserSubmissionItemDto>> GetUserSubmissionsAsync(
            int userId,
            int take,
            CancellationToken cancellationToken);
    }
}
