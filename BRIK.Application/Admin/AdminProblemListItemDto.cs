using BRIK.Domain.Enums;

namespace BRIK.Application.Admin
{
    /// <summary>Summary row of one problem in /Admin/Problems.aspx (F-16).</summary>
    public sealed class AdminProblemListItemDto
    {
        public int Id { get; set; }
        public string Title { get; set; }
        public string Slug { get; set; }
        public Difficulty Difficulty { get; set; }
        public ProblemStatus Status { get; set; }
        public int SampleTestCount { get; set; }
        public int HiddenTestCount { get; set; }
    }
}
