using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Common;

namespace BRIK.Application.Leaderboard
{
    public interface ILeaderboardQueries
    {
        PagedResult<LeaderboardEntryDto> GetPage(int skip, int take);

        PagedResult<LeaderboardEntryDto> GetPage(LeaderboardFilterOptions filter, int skip, int take);

        Task<UserRankSummaryDto> GetCurrentUserRankAsync(CancellationToken cancellationToken);

        Task<LeaderboardCommunityStatsDto> GetCommunityStatsAsync(CancellationToken cancellationToken);
    }
}
