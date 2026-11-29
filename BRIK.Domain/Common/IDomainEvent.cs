using System;

namespace BRIK.Domain.Common
{
    /// <summary>Marker for something meaningful that happened inside an aggregate.</summary>
    public interface IDomainEvent
    {
        /// <summary>UTC time the event occurred.</summary>
        DateTime OccurredAt { get; }
    }
}
