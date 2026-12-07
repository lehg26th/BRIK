using System;
using BRIK.Domain.Enums;

namespace BRIK.Application.Submissions
{
    /// <summary>
    /// Pure rules for the "faster than X% of accepted submissions in the same language" metric (F-30, GĐ-11).
    /// </summary>
    public static class RuntimePercentile
    {
        /// <summary>
        /// Only a completed, accepted Submit with a measured runtime takes part in the comparison.
        /// Keep in sync with the Where filter in EfSubmissionReadStore.CountAcceptedRuntimeRankAsync.
        /// </summary>
        public static bool IsEligible(SubmissionStatus status, SubmissionKind kind, Verdict? verdict, int? runtimeMs)
        {
            return status == SubmissionStatus.Completed
                && kind == SubmissionKind.Submit
                && verdict == Verdict.Accepted
                && runtimeMs.HasValue;
        }

        /// <summary>
        /// Percentage of the other submissions that are strictly slower, rounded to one decimal.
        /// Returns <c>null</c> when there is nothing to compare against.
        /// </summary>
        public static double? Compute(int slowerCount, int othersCount)
        {
            if (othersCount < 0) throw new ArgumentOutOfRangeException("othersCount");
            if (slowerCount < 0 || slowerCount > othersCount) throw new ArgumentOutOfRangeException("slowerCount");

            if (othersCount == 0)
            {
                return null;
            }

            return Math.Round(slowerCount * 100.0 / othersCount, 1, MidpointRounding.AwayFromZero);
        }
    }
}
