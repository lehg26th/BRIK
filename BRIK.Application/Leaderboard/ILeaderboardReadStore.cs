using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Common;

namespace BRIK.Application.Leaderboard
{
    public interface ILeaderboardReadStore
    {
        PagedResult<LeaderboardEntryDto> GetPage(int skip, int take);

        PagedResult<LeaderboardEntryDto> GetPage(LeaderboardFilterOptions filter, int skip, int take);

        Task<UserRankSummaryDto> GetUserRankAsync(int userId, CancellationToken cancellationToken);

        Task<LeaderboardCommunityStatsDto> GetCommunityStatsAsync(CancellationToken cancellationToken);
    }
}
