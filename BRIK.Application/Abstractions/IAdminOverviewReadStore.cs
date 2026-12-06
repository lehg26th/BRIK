using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Admin;

namespace BRIK.Application.Abstractions
{
    /// <summary>
    /// Admin-only read store for aggregate overview counters and live system status (/Admin/Default.aspx).
    /// </summary>
    public interface IAdminOverviewReadStore
    {
        Task<AdminOverviewDto> GetOverviewAsync(CancellationToken cancellationToken);
    }
}
