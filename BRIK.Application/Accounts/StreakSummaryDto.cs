using System;

namespace BRIK.Application.Accounts
{
    /// <summary>
    /// Lightweight summary of a user's consecutive active-day submission streak for header and profile display.
    /// </summary>
    public sealed class StreakSummaryDto
    {
        public static readonly StreakSummaryDto Empty = new StreakSummaryDto(0, 0, StreakStatus.Broken, null);

        public StreakSummaryDto(
            int currentStreakDays,
            int bestStreakDays,
            StreakStatus status,
            DateTime? lastActiveLocalDate)
        {
            CurrentStreakDays = currentStreakDays;
            BestStreakDays = bestStreakDays;
            Status = status;
            LastActiveLocalDate = lastActiveLocalDate;
        }

        public int CurrentStreakDays { get; private set; }

        public int BestStreakDays { get; private set; }

        public StreakStatus Status { get; private set; }

        public DateTime? LastActiveLocalDate { get; private set; }

        public bool IsActiveToday
        {
            get { return Status == StreakStatus.Active; }
        }
    }
}
