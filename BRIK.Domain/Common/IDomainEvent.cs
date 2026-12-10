using System;

namespace BRIK.Domain.Common
{
    public interface IDomainEvent
    {
        /// <summary>UTC time the event occurred.</summary>
        DateTime OccurredAt { get; }
    }
}
