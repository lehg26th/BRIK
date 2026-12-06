using System;

namespace BRIK.Application.Leaderboard
{
    /// <summary>
    /// Single row on the public leaderboard (F-34). Does not expose email or private account data.
    /// </summary>
    public sealed class LeaderboardEntryDto
    {
        public int Rank { get; set; }

        public int UserId { get; set; }

        public string UserName { get; set; }

        public int EasyCount { get; set; }

        public int MediumCount { get; set; }

        public int HardCount { get; set; }

        public int TotalPoints { get; set; }

        public DateTime? LastScoreAtUtc { get; set; }
    }
}
