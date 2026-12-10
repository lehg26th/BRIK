using System.Threading;
using System.Threading.Tasks;

namespace BRIK.Application.Statistics
{
    public interface IStatsService
    {
        Task<SiteStatsDto> GetSiteStatsAsync(CancellationToken cancellationToken);
    }
}
