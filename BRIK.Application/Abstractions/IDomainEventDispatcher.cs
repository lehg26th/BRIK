using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using BRIK.Domain.Common;

namespace BRIK.Application.Abstractions
{
    /// <summary>
    /// Sends domain events to every registered <see cref="IDomainEventHandler{TEvent}"/>.
    /// Called by the unit of work AFTER the transaction commits, so a failing handler does not
    /// roll back the change that raised the event (accepted trade-off).
    /// </summary>
    public interface IDomainEventDispatcher
    {
        Task DispatchAsync(IEnumerable<IDomainEvent> domainEvents, CancellationToken cancellationToken);
    }

    /// <summary>
    /// Reacts to one event type (e.g. SubmissionJudgedEvent). Register implementations in DI as
    /// IDomainEventHandler&lt;TEvent&gt;; a handler that writes data must call IUnitOfWork.SaveChangesAsync itself.
    /// </summary>
    public interface IDomainEventHandler<in TEvent> where TEvent : IDomainEvent
    {
        Task HandleAsync(TEvent domainEvent, CancellationToken cancellationToken);
    }
}
