using System.Collections.Generic;
using BRIK.Application.Problems;
using BRIK.Domain.Enums;

namespace BRIK.ViewModels
{
    public sealed class TierItem
    {
        public Difficulty Difficulty { get; set; }

        public string CssKey { get; set; }

        public string DifficultyLabel { get; set; }

        public int Points { get; set; }

        public int ProblemCount { get; set; }

        public string Summary { get; set; }

        public IReadOnlyList<ProblemListItemDto> Problems { get; set; }
    }
}
