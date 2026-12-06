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
            int safeSkip = skip < 0 ? 0 : skip;
            int safeTake = take <= 0 ? DefaultPageSize : Math.Min(take, MaxPageSize);

            return _readStore.GetPage(safeSkip, safeTake);
        }

        public Task<UserRankSummaryDto> GetCurrentUserRankAsync(CancellationToken cancellationToken)
        {
            if (!_currentUser.IsAuthenticated || !_currentUser.UserId.HasValue)
            {
                return Task.FromResult<UserRankSummaryDto>(null);
            }

            return _readStore.GetUserRankAsync(_currentUser.UserId.Value, cancellationToken);
        }
    }
}
