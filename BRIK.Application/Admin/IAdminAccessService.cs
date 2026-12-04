using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Common;
using BRIK.Application.Statistics;

namespace BRIK.Application.Admin
{
    /// <summary>
    /// Admin-only Application entry point enforcing role authorization at the service boundary (F-05 AC3).
    /// </summary>
    public interface IAdminAccessService
    {
        Task<Result<SiteStatsDto>> GetOverviewAsync(CancellationToken cancellationToken);
    }
}
