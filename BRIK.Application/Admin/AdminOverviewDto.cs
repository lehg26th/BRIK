using System;

namespace BRIK.Application.Admin
{
    /// <summary>
    /// Aggregate platform metrics and database/queue health summary for /Admin/Default.aspx.
    /// </summary>
    public sealed class AdminOverviewDto
    {
        public int TotalProblems { get; set; }

        public int PublishedProblems { get; set; }

        public int DraftProblems { get; set; }

        public int ArchivedProblems { get; set; }

        public int TotalUsers { get; set; }

        public int AdminUsers { get; set; }

        public int LockedUsers { get; set; }

        public int TotalTags { get; set; }

        public int TotalSubmitCount { get; set; }

        public int CompletedSubmitCount { get; set; }

        public int AcceptedSubmitCount { get; set; }

        public int AcceptanceRatePercent
        {
            get
            {
                return CompletedSubmitCount > 0
                    ? (int)Math.Round((double)AcceptedSubmitCount / CompletedSubmitCount * 100, MidpointRounding.AwayFromZero)
                    : 0;
            }
        }

        public int PendingCount { get; set; }

        public int RunningCount { get; set; }

        public long DbLatencyMs { get; set; }

        public DateTime CheckedAtUtc { get; set; }
    }
}
