namespace BRIK.Application.Leaderboard
{
    /// <summary>
    /// Personal rank summary banner for the signed-in user on the leaderboard (F-33, F-34).
    /// </summary>
    public sealed class UserRankSummaryDto
    {
        public int Rank { get; set; }

        public int UserId { get; set; }

        public string UserName { get; set; }

        public int EasyCount { get; set; }

        public int MediumCount { get; set; }

        public int HardCount { get; set; }

        public int TotalPoints { get; set; }
    }
}
