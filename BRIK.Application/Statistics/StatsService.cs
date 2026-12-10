using System;
using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Abstractions;

namespace BRIK.Application.Statistics
{
    public sealed class StatsService : IStatsService
    {
        private readonly IStatsReadStore _store;

        public StatsService(IStatsReadStore store)
        {
            if (store == null) throw new ArgumentNullException("store");
            _store = store;
        }

        public Task<SiteStatsDto> GetSiteStatsAsync(CancellationToken cancellationToken)
        {
            return _store.GetSiteStatsAsync(cancellationToken);
        }
    }
}
