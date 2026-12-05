using System.Collections.Generic;
using BRIK.Domain.Enums;

namespace BRIK.Application.Admin
{
    /// <summary>Editable problem fields loaded into /Admin/ProblemEdit.aspx?id= (F-17, BR-19: no test cases).</summary>
    public sealed class AdminProblemEditDto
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
        public IReadOnlyList<int> SelectedTagIds { get; set; }
    }
}
