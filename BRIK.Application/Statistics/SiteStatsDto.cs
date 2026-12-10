using System.Collections.Generic;

namespace BRIK.Application.Statistics
{
    public sealed class SiteStatsDto
    {
        public int TotalProblems { get; set; }

        public int EasyProblems { get; set; }

        public int MediumProblems { get; set; }

        public int HardProblems { get; set; }

        public IReadOnlyList<string> Languages { get; set; }

        public int JudgedSubmissions { get; set; }

        public int RankedUsers { get; set; }
    }
}
