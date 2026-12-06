using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Common;

namespace BRIK.Application.Admin
{
    /// <summary>Admin write-side use cases for creating, renaming, and deleting tags (F-41, Q-28).</summary>
    public interface IAdminTagService
    {
        Task<Result<int>> CreateAsync(SaveAdminTagRequest request, CancellationToken cancellationToken);

        Task<Result> RenameAsync(int tagId, SaveAdminTagRequest request, CancellationToken cancellationToken);

        Task<Result<string>> DeleteAsync(int tagId, CancellationToken cancellationToken);
    }
}
