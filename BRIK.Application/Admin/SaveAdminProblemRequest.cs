using System.Collections.Generic;
using BRIK.Domain.Enums;

namespace BRIK.Application.Admin
{
    /// <summary>Admin input for creating or updating a problem (UC-10, F-17).</summary>
    public sealed class SaveAdminProblemRequest
    {
        public SaveAdminProblemRequest(
            string title,
            string slug,
            string description,
            Difficulty difficulty,
            string functionSignature,
            int? timeLimitMs,
            int? memoryLimitMb,
            IReadOnlyList<int> tagIds)
        {
            Title = title;
            Slug = slug;
            Description = description;
            Difficulty = difficulty;
            FunctionSignature = functionSignature;
            TimeLimitMs = timeLimitMs;
            MemoryLimitMb = memoryLimitMb;
            TagIds = tagIds;
        }

        public string Title { get; private set; }
        public string Slug { get; private set; }
        public string Description { get; private set; }
        public Difficulty Difficulty { get; private set; }
        public string FunctionSignature { get; private set; }
        public int? TimeLimitMs { get; private set; }
        public int? MemoryLimitMb { get; private set; }
        public IReadOnlyList<int> TagIds { get; private set; }
    }
}
