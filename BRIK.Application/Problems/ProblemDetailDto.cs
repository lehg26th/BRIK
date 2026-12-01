using System.Collections.Generic;
using BRIK.Domain.Enums;

namespace BRIK.Application.Problems
{
    /// <summary>
    /// Public problem detail DTO (F-13, F-20). Contains sample tests only — never hidden tests (BR-19).
    /// </summary>
    public sealed class ProblemDetailDto
    {
        public int Id { get; set; }
        public string Title { get; set; }
        public string Slug { get; set; }
        public string Description { get; set; }
        public Difficulty Difficulty { get; set; }
        public string FunctionSignature { get; set; }
        public int TimeLimitMs { get; set; }
        public int MemoryLimitMb { get; set; }
        public ProblemStatus Status { get; set; }
        public IReadOnlyList<string> Tags { get; set; }
        public IReadOnlyList<SampleTestDto> SampleTests { get; set; }
    }
}
