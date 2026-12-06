using System.Collections.Generic;
using BRIK.Domain.Enums;

namespace BRIK.Application.Admin
{
    /// <summary>
    /// Problem summary and full ordered test case list (sample + hidden) for Admin management only (F-19, BR-19).
    /// </summary>
    public sealed class AdminProblemTestCasesDto
    {
        public int ProblemId { get; set; }
        public string ProblemTitle { get; set; }
        public string ProblemSlug { get; set; }
        public ProblemStatus ProblemStatus { get; set; }
        public string FunctionSignature { get; set; }
        public int SampleCount { get; set; }
        public int HiddenCount { get; set; }
        public IReadOnlyList<AdminTestCaseItemDto> TestCases { get; set; }
    }
}
