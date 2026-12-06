using System;
using BRIK.Application.Accounts;
using Xunit;

namespace BRIK.Tests.Application.Accounts
{
    public sealed class StreakCalculatorTests
    {
        [Fact]
        public void CalculateFromUtcTimestamps_NullOrEmpty_ReturnsBrokenZeroStreak()
        {
            var nowUtc = new DateTime(2026, 12, 6, 3, 0, 0, DateTimeKind.Utc); // 10:00 +07 on Dec 6

            StreakSummaryDto nullResult = StreakCalculator.CalculateFromUtcTimestamps(null, nowUtc);
            StreakSummaryDto emptyResult = StreakCalculator.CalculateFromUtcTimestamps(new DateTime[0], nowUtc);

            Assert.Equal(0, nullResult.CurrentStreakDays);
            Assert.Equal(0, nullResult.BestStreakDays);
            Assert.Equal(StreakStatus.Broken, nullResult.Status);
            Assert.False(nullResult.IsActiveToday);
            Assert.Null(nullResult.LastActiveLocalDate);

            Assert.Equal(0, emptyResult.CurrentStreakDays);
            Assert.Equal(0, emptyResult.BestStreakDays);
            Assert.Equal(StreakStatus.Broken, emptyResult.Status);
        }

        [Fact]
        public void CalculateFromUtcTimestamps_SubmittedTodayAndConsecutiveDays_ReturnsActiveStreak()
        {
            var nowUtc = new DateTime(2026, 12, 6, 3, 0, 0, DateTimeKind.Utc); // Dec 6 10:00 +07
            var timestamps = new[]
            {
                new DateTime(2026, 12, 1, 5, 0, 0, DateTimeKind.Utc),  // Dec 1 12:00 +07 (older isolated day)
                new DateTime(2026, 12, 4, 2, 0, 0, DateTimeKind.Utc),  // Dec 4 09:00 +07
                new DateTime(2026, 12, 5, 14, 0, 0, DateTimeKind.Utc), // Dec 5 21:00 +07
                new DateTime(2026, 12, 6, 1, 0, 0, DateTimeKind.Utc),  // Dec 6 08:00 +07
                new DateTime(2026, 12, 6, 2, 30, 0, DateTimeKind.Utc)  // Dec 6 09:30 +07 (same day duplicate)
            };

            StreakSummaryDto result = StreakCalculator.CalculateFromUtcTimestamps(timestamps, nowUtc);

            Assert.Equal(3, result.CurrentStreakDays);
            Assert.Equal(3, result.BestStreakDays);
            Assert.Equal(StreakStatus.Active, result.Status);
            Assert.True(result.IsActiveToday);
            Assert.Equal(new DateTime(2026, 12, 6), result.LastActiveLocalDate);
        }

        [Fact]
        public void CalculateFromUtcTimestamps_SubmittedYesterdayOnly_ReturnsGracePeriodWithPreviousRun()
        {
            var nowUtc = new DateTime(2026, 12, 6, 3, 0, 0, DateTimeKind.Utc); // Dec 6 10:00 +07
            var timestamps = new[]
            {
                new DateTime(2026, 12, 4, 4, 0, 0, DateTimeKind.Utc),  // Dec 4 11:00 +07
                new DateTime(2026, 12, 5, 10, 0, 0, DateTimeKind.Utc)  // Dec 5 17:00 +07
            };

            StreakSummaryDto result = StreakCalculator.CalculateFromUtcTimestamps(timestamps, nowUtc);

            Assert.Equal(2, result.CurrentStreakDays);
            Assert.Equal(2, result.BestStreakDays);
            Assert.Equal(StreakStatus.GracePeriod, result.Status);
            Assert.False(result.IsActiveToday);
            Assert.Equal(new DateTime(2026, 12, 5), result.LastActiveLocalDate);
        }

        [Fact]
        public void CalculateFromUtcTimestamps_MissedYesterday_ResetsCurrentStreakWhileKeepingBest()
        {
            var nowUtc = new DateTime(2026, 12, 6, 3, 0, 0, DateTimeKind.Utc); // Dec 6 10:00 +07
            var timestamps = new[]
            {
                new DateTime(2026, 12, 1, 5, 0, 0, DateTimeKind.Utc),
                new DateTime(2026, 12, 2, 5, 0, 0, DateTimeKind.Utc),
                new DateTime(2026, 12, 3, 5, 0, 0, DateTimeKind.Utc),
                new DateTime(2026, 12, 4, 5, 0, 0, DateTimeKind.Utc)   // Last submit was 2 days ago
            };

            StreakSummaryDto result = StreakCalculator.CalculateFromUtcTimestamps(timestamps, nowUtc);

            Assert.Equal(0, result.CurrentStreakDays);
            Assert.Equal(4, result.BestStreakDays);
            Assert.Equal(StreakStatus.Broken, result.Status);
            Assert.False(result.IsActiveToday);
            Assert.Equal(new DateTime(2026, 12, 4), result.LastActiveLocalDate);
        }

        [Fact]
        public void CalculateFromUtcTimestamps_UsesVietnamMidnightBoundaryUtcPlus7()
        {
            // Now is Dec 6 00:05 +07 == Dec 5 17:05 UTC.
            var nowUtc = new DateTime(2026, 12, 5, 17, 5, 0, DateTimeKind.Utc);
            var timestamps = new[]
            {
                // Dec 5 23:55 +07 == Dec 5 16:55 UTC (still "yesterday" in VN even though same UTC date)
                new DateTime(2026, 12, 5, 16, 55, 0, DateTimeKind.Utc),
                // Dec 6 00:02 +07 == Dec 5 17:02 UTC (already "today" in VN)
                new DateTime(2026, 12, 5, 17, 2, 0, DateTimeKind.Utc)
            };

            StreakSummaryDto result = StreakCalculator.CalculateFromUtcTimestamps(timestamps, nowUtc);

            Assert.Equal(2, result.CurrentStreakDays);
            Assert.Equal(2, result.BestStreakDays);
            Assert.Equal(StreakStatus.Active, result.Status);
            Assert.Equal(new DateTime(2026, 12, 6), result.LastActiveLocalDate);
        }

        [Fact]
        public void CalculateFromUtcTimestamps_DbUnspecifiedTimestampsAreTreatedAsUtc()
        {
            var nowUtc = new DateTime(2026, 12, 6, 17, 30, 0, DateTimeKind.Utc); // Dec 7 00:30 +07
            var timestamps = new[]
            {
                new DateTime(2026, 12, 6, 16, 59, 0, DateTimeKind.Unspecified) // Dec 6 23:59 +07 (yesterday)
            };

            StreakSummaryDto result = StreakCalculator.CalculateFromUtcTimestamps(timestamps, nowUtc);

            Assert.Equal(1, result.CurrentStreakDays);
            Assert.Equal(StreakStatus.GracePeriod, result.Status);
            Assert.Equal(new DateTime(2026, 12, 6), result.LastActiveLocalDate);
        }
    }
}
