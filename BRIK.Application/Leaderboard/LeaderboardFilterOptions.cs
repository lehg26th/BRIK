using BRIK.Domain.Enums;

namespace BRIK.Application.Leaderboard
{
    /// <summary>
    /// Supported sort orders for the public leaderboard table (F-34).
    /// </summary>
    public enum LeaderboardSort
    {
        Rank = 0,
        PointsDesc = 1,
        SolvedDesc = 2,
        HardDesc = 3
    }

    /// <summary>
    /// Query filters and sort options for the public leaderboard (F-34).
    /// </summary>
    public sealed class LeaderboardFilterOptions
    {
        public string Search { get; set; }

        public Difficulty? DifficultyFilter { get; set; }

        public LeaderboardSort Sort { get; set; }
    }
}
