using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Statistics;

namespace BRIK.Application.Abstractions
{
    public interface IStatsReadStore
    {
        Task<SiteStatsDto> GetSiteStatsAsync(CancellationToken cancellationToken);
    }
}
