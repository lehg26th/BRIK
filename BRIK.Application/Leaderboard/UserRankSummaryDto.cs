namespace BRIK.Application.Leaderboard
{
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
