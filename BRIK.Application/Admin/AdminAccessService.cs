using System;
using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Abstractions;
using BRIK.Application.Common;
using BRIK.Application.Statistics;

namespace BRIK.Application.Admin
{
    /// <summary>
    /// Verifies <see cref="AdminAuthorization.RequireAdmin"/> before returning admin overview metrics (F-05 AC3).
    /// Non-admin callers always receive <see cref="ErrorType.Forbidden"/> without touching persistence.
    /// </summary>
    public sealed class AdminAccessService : IAdminAccessService
    {
        private readonly ICurrentUser _currentUser;
        private readonly IStatsReadStore _statsStore;

        public AdminAccessService(ICurrentUser currentUser, IStatsReadStore statsStore)
        {
            if (currentUser == null) throw new ArgumentNullException("currentUser");
            if (statsStore == null) throw new ArgumentNullException("statsStore");

            _currentUser = currentUser;
            _statsStore = statsStore;
        }

        public async Task<Result<SiteStatsDto>> GetOverviewAsync(CancellationToken cancellationToken)
        {
            Result auth = AdminAuthorization.RequireAdmin(_currentUser);
            if (auth.IsFailure)
            {
                return Result<SiteStatsDto>.Failure(auth.Error);
            }

            SiteStatsDto stats = await _statsStore.GetSiteStatsAsync(cancellationToken).ConfigureAwait(false);
            return Result<SiteStatsDto>.Success(stats);
        }
    }
}
