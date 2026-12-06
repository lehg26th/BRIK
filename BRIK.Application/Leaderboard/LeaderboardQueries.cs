using System;
using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Abstractions;
using BRIK.Application.Common;

namespace BRIK.Application.Leaderboard
{
    /// <summary>
    /// Coordinates leaderboard pagination and current-user rank lookup (F-34, GĐ-13).
    /// </summary>
    public sealed class LeaderboardQueries : ILeaderboardQueries
    {
        public const int DefaultPageSize = 10;
        public const int MaxPageSize = 50;

        private readonly ILeaderboardReadStore _readStore;
        private readonly ICurrentUser _currentUser;

        public LeaderboardQueries(ILeaderboardReadStore readStore, ICurrentUser currentUser)
        {
            if (readStore == null) throw new ArgumentNullException("readStore");
            if (currentUser == null) throw new ArgumentNullException("currentUser");

            _readStore = readStore;
            _currentUser = currentUser;
        }

        public PagedResult<LeaderboardEntryDto> GetPage(int skip, int take)
        {
            int safeSkip;
            int safeTake;
            NormalizePaging(skip, take, out safeSkip, out safeTake);

            return _readStore.GetPage(safeSkip, safeTake);
        }

        public PagedResult<LeaderboardEntryDto> GetPage(LeaderboardFilterOptions filter, int skip, int take)
        {
            int safeSkip;
            int safeTake;
            NormalizePaging(skip, take, out safeSkip, out safeTake);

            return _readStore.GetPage(filter, safeSkip, safeTake);
        }

        public Task<UserRankSummaryDto> GetCurrentUserRankAsync(CancellationToken cancellationToken)
        {
            if (!_currentUser.IsAuthenticated || !_currentUser.UserId.HasValue)
            {
                return Task.FromResult<UserRankSummaryDto>(null);
            }

            return _readStore.GetUserRankAsync(_currentUser.UserId.Value, cancellationToken);
        }

        public Task<LeaderboardCommunityStatsDto> GetCommunityStatsAsync(CancellationToken cancellationToken)
        {
            return _readStore.GetCommunityStatsAsync(cancellationToken);
        }

        private static void NormalizePaging(int skip, int take, out int safeSkip, out int safeTake)
        {
            safeSkip = skip < 0 ? 0 : skip;
            safeTake = take <= 0 ? DefaultPageSize : Math.Min(take, MaxPageSize);
        }
    }
}
