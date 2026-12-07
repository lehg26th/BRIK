using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Common;

namespace BRIK.Application.Comments
{
    public interface ICommentService
    {
        Task<CommentThreadViewDto> GetThreadAsync(int problemId, CancellationToken cancellationToken);

        Task<Result<int>> CreateAsync(int problemId, string body, CancellationToken cancellationToken);

        Task<Result<int>> ReplyAsync(int parentCommentId, string body, CancellationToken cancellationToken);

        Task<Result> EditAsync(int commentId, string body, CancellationToken cancellationToken);

        Task<Result> DeleteAsync(int commentId, CancellationToken cancellationToken);
    }
}
