using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Abstractions;
using BRIK.Domain.Events;

namespace BRIK.Application.Submissions.Events
{
    /// <summary>
    /// Q-30: the only reaction to a judged Submit is a trace line (no data is written, so this handler
    /// never calls IUnitOfWork). Stateless: registered as Transient.
    /// </summary>
    public sealed class SubmissionJudgedLogHandler : IDomainEventHandler<SubmissionJudgedEvent>
    {
        public Task HandleAsync(SubmissionJudgedEvent domainEvent, CancellationToken cancellationToken)
        {
            if (domainEvent == null) throw new ArgumentNullException("domainEvent");

            Trace.TraceInformation(
                "Submission judged: SubmissionId={0}, UserId={1}, ProblemId={2}, Verdict={3}, OccurredAt={4:o}",
                domainEvent.SubmissionId, domainEvent.UserId, domainEvent.ProblemId,
                domainEvent.Verdict, domainEvent.OccurredAt);

            return Task.CompletedTask;
        }
    }
}
