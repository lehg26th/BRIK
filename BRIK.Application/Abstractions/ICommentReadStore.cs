using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Comments;

namespace BRIK.Application.Abstractions
{
    public interface ICommentReadStore
    {
        Task<CommentThreadDto> GetThreadAsync(
            int problemId,
            int? currentUserId,
            bool isAdmin,
            CancellationToken cancellationToken);
    }
}
