using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Statistics;

namespace BRIK.Application.Abstractions
{
    /// <summary>
    /// Read-only persistence queries for aggregate site statistics.
    /// </summary>
    public interface IStatsReadStore
    {
        Task<SiteStatsDto> GetSiteStatsAsync(CancellationToken cancellationToken);
    }
}
