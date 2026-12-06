using System;
using BRIK.Domain.Enums;

namespace BRIK.Application.Admin
{
    /// <summary>Summary row of one submission in /Admin/Submissions.aspx (F-43).</summary>
    public sealed class AdminSubmissionListItemDto
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public string UserName { get; set; }
        public int ProblemId { get; set; }
        public string ProblemTitle { get; set; }
        public string ProblemSlug { get; set; }
        public Language Language { get; set; }
        public SubmissionKind Kind { get; set; }
        public SubmissionStatus Status { get; set; }
        public Verdict? Verdict { get; set; }
        public int PassedTests { get; set; }
        public int TotalTests { get; set; }
        public int? RuntimeMs { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
