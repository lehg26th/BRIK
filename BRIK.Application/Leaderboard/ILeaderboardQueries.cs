using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Common;

namespace BRIK.Application.Leaderboard
{
    /// <summary>
    /// Read use cases for the public leaderboard and signed-in user rank summary (F-34).
    /// </summary>
    public interface ILeaderboardQueries
    {
        PagedResult<LeaderboardEntryDto> GetPage(int skip, int take);

        PagedResult<LeaderboardEntryDto> GetPage(LeaderboardFilterOptions filter, int skip, int take);

        Task<UserRankSummaryDto> GetCurrentUserRankAsync(CancellationToken cancellationToken);

        Task<LeaderboardCommunityStatsDto> GetCommunityStatsAsync(CancellationToken cancellationToken);
    }
}
