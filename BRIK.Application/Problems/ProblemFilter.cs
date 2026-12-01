using System;
using BRIK.Domain.Enums;

namespace BRIK.Application.Problems
{
    /// <summary>
    /// Immutable filter criteria for searching published problems (F-10).
    /// </summary>
    public sealed class ProblemFilter
    {
        public ProblemFilter(Difficulty? difficulty = null, string tag = null, string search = null)
        {
            Difficulty = difficulty;
            Tag = NormalizeOptional(tag);
            Search = NormalizeOptional(search);
        }

        public Difficulty? Difficulty { get; private set; }
        public string Tag { get; private set; }
        public string Search { get; private set; }

        /// <summary>
        /// Parses a query-string difficulty value; invalid values are ignored as null (GĐ-25).
        /// </summary>
        public static Difficulty? ParseDifficulty(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return null;

            var trimmed = raw.Trim();
            int numeric;
            if (int.TryParse(trimmed, out numeric)) return null;

            Difficulty parsed;
            if (Enum.TryParse(trimmed, true, out parsed) && Enum.IsDefined(typeof(Difficulty), parsed))
                return parsed;

            return null;
        }

        private static string NormalizeOptional(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return null;
            return value.Trim();
        }
    }
}
