using System.Threading;
using System.Threading.Tasks;

namespace BRIK.Application.Statistics
{
    /// <summary>
    /// Application query service for public platform statistics.
    /// </summary>
    public interface IStatsService
    {
        Task<SiteStatsDto> GetSiteStatsAsync(CancellationToken cancellationToken);
    }
}
