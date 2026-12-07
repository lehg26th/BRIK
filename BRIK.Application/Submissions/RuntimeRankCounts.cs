namespace BRIK.Application.Submissions
{
    /// <summary>
    /// Raw counts read from the store: accepted submissions of the same problem/language (excluding the current one)
    /// and how many of them are strictly slower than the current one.
    /// </summary>
    public sealed class RuntimeRankCounts
    {
        public static readonly RuntimeRankCounts Empty = new RuntimeRankCounts(0, 0);

        public RuntimeRankCounts(int slowerCount, int othersCount)
        {
            SlowerCount = slowerCount;
            OthersCount = othersCount;
        }

        public int SlowerCount { get; private set; }
        public int OthersCount { get; private set; }
    }
}
