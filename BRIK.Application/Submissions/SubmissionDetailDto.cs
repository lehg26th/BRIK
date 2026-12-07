using System;
using BRIK.Domain.Enums;

namespace BRIK.Application.Submissions
{
    public sealed class SubmissionDetailDto
    {
        public SubmissionDetailDto(
            int id,
            int userId,
            string userName,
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
            int? failedSampleOrder,
            string compileOutput,
            string sourceCode,
            DateTime createdAt,
            DateTime? judgedAt)
        {
            Id = id;
            UserId = userId;
            UserName = userName;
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
            FailedSampleOrder = failedSampleOrder;
            CompileOutput = compileOutput;
            SourceCode = sourceCode;
            CreatedAt = createdAt;
            JudgedAt = judgedAt;
        }

        public int Id { get; private set; }
        public int UserId { get; private set; }
        public string UserName { get; private set; }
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
        public int? FailedSampleOrder { get; private set; }
        public string CompileOutput { get; private set; }
        public string SourceCode { get; private set; }
        public DateTime CreatedAt { get; private set; }
        public DateTime? JudgedAt { get; private set; }

        /// <summary>
        /// Runtime comparison against other accepted submissions (F-30); null when the submission is not eligible.
        /// </summary>
        public RuntimeComparisonDto RuntimeComparison { get; private set; }

        internal void AttachRuntimeComparison(RuntimeComparisonDto comparison)
        {
            RuntimeComparison = comparison;
        }
    }
}
