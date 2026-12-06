namespace BRIK.Application.Leaderboard
{
    /// <summary>
    /// Aggregate community statistics shown on the leaderboard sidebar (F-34).
    /// </summary>
    public sealed class LeaderboardCommunityStatsDto
    {
        public int RankedUsers { get; set; }

        public int JudgedSubmissions { get; set; }

        public int PublishedProblems { get; set; }
    }
}
