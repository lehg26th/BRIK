namespace BRIK.Application.Submissions
{
    /// <summary>
    /// Result of the runtime comparison shown next to the runtime on the submission detail page.
    /// </summary>
    public sealed class RuntimeComparisonDto
    {
        public RuntimeComparisonDto(int othersCount, double? fasterThanPercent)
        {
            OthersCount = othersCount;
            FasterThanPercent = fasterThanPercent;
        }

        public int OthersCount { get; private set; }

        /// <summary>Percent (0..100, one decimal) of other accepted submissions that are slower; null when none exist.</summary>
        public double? FasterThanPercent { get; private set; }

        /// <summary>True when no other accepted Submit exists for this problem and language.</summary>
        public bool IsFirstAcceptedInLanguage
        {
            get { return OthersCount == 0; }
        }
    }
}
