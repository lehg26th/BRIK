using System;
using BRIK.Domain.Common;
using BRIK.Domain.Enums;

namespace BRIK.Domain.Events
{
    /// <summary>
    /// Raised when a Submit (never a Run, BR-10) finishes judging. Handled by SubmissionJudgedLogHandler (log only, Q-30); statistics are computed directly from Submissions.
    /// </summary>
    public sealed class SubmissionJudgedEvent : IDomainEvent
    {
        public SubmissionJudgedEvent(int submissionId, int userId, int problemId, Verdict verdict, DateTime occurredAt)
        {
            SubmissionId = submissionId;
            UserId = userId;
            ProblemId = problemId;
            Verdict = verdict;
            OccurredAt = occurredAt;
        }

        public int SubmissionId { get; private set; }
        public int UserId { get; private set; }
        public int ProblemId { get; private set; }
        public Verdict Verdict { get; private set; }
        public DateTime OccurredAt { get; private set; }
    }
}
