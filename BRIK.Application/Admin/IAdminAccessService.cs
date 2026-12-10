using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Common;
using BRIK.Application.Statistics;

namespace BRIK.Application.Admin
{
    public interface IAdminAccessService
    {
        Task<Result<SiteStatsDto>> GetOverviewAsync(CancellationToken cancellationToken);
    }
}
