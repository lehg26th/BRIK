using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Common;

namespace BRIK.Application.Submissions
{
    public interface ISubmissionService
    {
        Task<Result<SubmissionPendingDto>> RunAsync(SubmissionRequest request, CancellationToken cancellationToken);

        Task<Result<SubmissionPendingDto>> SubmitAsync(SubmissionRequest request, CancellationToken cancellationToken);
    }
}
