using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Admin;

namespace BRIK.Application.Abstractions
{
    /// <summary>
    /// Admin-only read store for listing tags with problem usage counts (F-41).
    /// </summary>
    public interface IAdminTagReadStore
    {
        Task<IReadOnlyList<AdminTagListItemDto>> GetTagsAsync(CancellationToken cancellationToken);
    }
}
