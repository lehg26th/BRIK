using System;
using BRIK.Domain.Enums;

namespace BRIK.Application.Submissions
{
    public sealed class SubmissionPendingDto
    {
        public SubmissionPendingDto(int id, int problemId, SubmissionKind kind, SubmissionStatus status, DateTime createdAt)
        {
            Id = id;
            ProblemId = problemId;
            Kind = kind;
            Status = status;
            CreatedAt = createdAt;
        }

        public int Id { get; private set; }
        public int ProblemId { get; private set; }
        public SubmissionKind Kind { get; private set; }
        public SubmissionStatus Status { get; private set; }
        public DateTime CreatedAt { get; private set; }
    }
}
