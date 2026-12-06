using System;
using System.Collections.Generic;
using System.Linq;

namespace BRIK.Application.Accounts
{
    /// <summary>
    /// Pure streak calculation helpers using fixed Vietnam timezone (UTC+7, no DST).
    /// </summary>
    public static class StreakCalculator
    {
        public static readonly TimeSpan VietnamUtcOffset = TimeSpan.FromHours(7);

        /// <summary>
        /// Converts a UTC (or EF Unspecified UTC) timestamp into its Vietnam calendar date (UTC+7).
        /// </summary>
        public static DateTime ToVietnamDate(DateTime utcTimestamp)
        {
            DateTime utc = utcTimestamp.Kind == DateTimeKind.Local
                ? utcTimestamp.ToUniversalTime()
                : utcTimestamp;

            return DateTime.SpecifyKind(utc.Add(VietnamUtcOffset).Date, DateTimeKind.Unspecified);
        }

        /// <summary>
        /// Computes current streak, today/grace/broken state, best streak, and last active date in UTC+7.
        /// </summary>
        public static StreakSummaryDto CalculateFromUtcTimestamps(IEnumerable<DateTime> submitUtcTimestamps, DateTime nowUtc)
        {
            if (submitUtcTimestamps == null)
            {
                return StreakSummaryDto.Empty;
            }

            List<DateTime> sortedDays = submitUtcTimestamps
                .Select(ToVietnamDate)
                .Distinct()
                .OrderBy(d => d)
                .ToList();

            if (sortedDays.Count == 0)
            {
                return StreakSummaryDto.Empty;
            }

            int best = CalculateBestStreakDays(sortedDays);
            DateTime lastActive = sortedDays[sortedDays.Count - 1];
            DateTime today = ToVietnamDate(nowUtc);
            DateTime yesterday = today.AddDays(-1);

            var daySet = new HashSet<DateTime>(sortedDays);
            if (daySet.Contains(today))
            {
                return new StreakSummaryDto(CountBackwardRun(daySet, today), best, StreakStatus.Active, lastActive);
            }

            if (daySet.Contains(yesterday))
            {
                return new StreakSummaryDto(CountBackwardRun(daySet, yesterday), best, StreakStatus.GracePeriod, lastActive);
            }

            return new StreakSummaryDto(0, best, StreakStatus.Broken, lastActive);
        }

        /// <summary>
        /// Computes the longest run of consecutive calendar days present in <paramref name="activeDates"/>.
        /// </summary>
        public static int CalculateBestStreakDays(IEnumerable<DateTime> activeDates)
        {
            if (activeDates == null)
            {
                return 0;
            }

            List<DateTime> sortedDays = activeDates
                .Select(d => d.Date)
                .Distinct()
                .OrderBy(d => d)
                .ToList();

            if (sortedDays.Count == 0)
            {
                return 0;
            }

            int best = 1;
            int current = 1;
            for (int i = 1; i < sortedDays.Count; i++)
            {
                if (sortedDays[i] == sortedDays[i - 1].AddDays(1))
                {
                    current++;
                    if (current > best)
                    {
                        best = current;
                    }
                }
                else
                {
                    current = 1;
                }
            }

            return best;
        }

        private static int CountBackwardRun(HashSet<DateTime> daySet, DateTime anchorDate)
        {
            int count = 0;
            DateTime cursor = anchorDate;
            while (daySet.Contains(cursor))
            {
                count++;
                cursor = cursor.AddDays(-1);
            }

            return count;
        }
    }
}
