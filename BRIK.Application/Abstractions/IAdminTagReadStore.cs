using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Admin;

namespace BRIK.Application.Abstractions
{
    public interface IAdminTagReadStore
    {
        Task<IReadOnlyList<AdminTagListItemDto>> GetTagsAsync(CancellationToken cancellationToken);
    }
}
