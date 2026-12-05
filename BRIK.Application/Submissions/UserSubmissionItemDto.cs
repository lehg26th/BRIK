using System;
using BRIK.Domain.Enums;

namespace BRIK.Application.Submissions
{
    public sealed class UserSubmissionItemDto
    {
        public UserSubmissionItemDto(
            int id,
            int problemId,
            string problemTitle,
            string problemSlug,
            Language language,
            SubmissionKind kind,
            SubmissionStatus status,
            Verdict? verdict,
            int passedTests,
            int totalTests,
            int? runtimeMs,
            DateTime createdAt)
        {
            Id = id;
            ProblemId = problemId;
            ProblemTitle = problemTitle;
            ProblemSlug = problemSlug;
            Language = language;
            Kind = kind;
            Status = status;
            Verdict = verdict;
            PassedTests = passedTests;
            TotalTests = totalTests;
            RuntimeMs = runtimeMs;
            CreatedAt = createdAt;
        }

        public int Id { get; private set; }
        public int ProblemId { get; private set; }
        public string ProblemTitle { get; private set; }
        public string ProblemSlug { get; private set; }
        public Language Language { get; private set; }
        public SubmissionKind Kind { get; private set; }
        public SubmissionStatus Status { get; private set; }
        public Verdict? Verdict { get; private set; }
        public int PassedTests { get; private set; }
        public int TotalTests { get; private set; }
        public int? RuntimeMs { get; private set; }
        public DateTime CreatedAt { get; private set; }
    }
}
