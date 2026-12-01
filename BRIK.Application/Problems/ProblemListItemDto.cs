using System.Collections.Generic;
using BRIK.Domain.Enums;

namespace BRIK.Application.Problems
{
    /// <summary>
    /// Public list item DTO for a published problem (F-10, F-11, F-12).
    /// </summary>
    public sealed class ProblemListItemDto
    {
        public int Id { get; set; }
        public string Title { get; set; }
        public string Slug { get; set; }
        public Difficulty Difficulty { get; set; }
        public IReadOnlyList<string> Tags { get; set; }

        /// <summary>True when the current user has at least one Accepted Submit (F-11).</summary>
        public bool IsSolved { get; set; }

        /// <summary>
        /// True when the current user has at least one Submit but none Accepted yet (F-11, GĐ-10).
        /// Always false for anonymous users and for Run submissions.
        /// </summary>
        public bool IsAttempted { get; set; }

        /// <summary>Ratio of Accepted Submits over total Submits in [0, 1] (F-12, BR-10).</summary>
        public double AcceptanceRate { get; set; }
    }
}
