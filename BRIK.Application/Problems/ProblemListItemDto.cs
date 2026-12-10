using System.Collections.Generic;
using BRIK.Domain.Enums;

namespace BRIK.Application.Problems
{
    public sealed class ProblemListItemDto
    {
        public int Id { get; set; }
        public string Title { get; set; }
        public string Slug { get; set; }
        public Difficulty Difficulty { get; set; }
        public IReadOnlyList<string> Tags { get; set; }

        /// <summary>True when the current user has at least one Accepted Submit.</summary>
        public bool IsSolved { get; set; }

        /// <summary>
        /// True when the current user has at least one Submit but none Accepted yet.
        /// Always false for anonymous users and for Run submissions.
        /// </summary>
        public bool IsAttempted { get; set; }

        /// <summary>Ratio of Accepted Submits over total Submits in [0, 1]; Run is not counted.</summary>
        public double AcceptanceRate { get; set; }
    }
}
