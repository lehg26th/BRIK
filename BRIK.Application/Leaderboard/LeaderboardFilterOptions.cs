using BRIK.Domain.Enums;

namespace BRIK.Application.Leaderboard
{
    public enum LeaderboardSort
    {
        Rank = 0,
        PointsDesc = 1,
        SolvedDesc = 2,
        HardDesc = 3
    }

    public sealed class LeaderboardFilterOptions
    {
        public string Search { get; set; }

        public Difficulty? DifficultyFilter { get; set; }

        public LeaderboardSort Sort { get; set; }
    }
}
