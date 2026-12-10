using System;
using System.Collections.Generic;

namespace BRIK.Domain.Common
{
    public abstract class BaseEntity
    {
        private readonly List<IDomainEvent> _domainEvents = new List<IDomainEvent>();

        public int Id { get; protected set; }

        /// <summary>UTC creation time, supplied by the caller (IClock).</summary>
        public DateTime CreatedAt { get; protected set; }

        /// <summary>Events raised since the last <see cref="ClearDomainEvents"/>. Not persisted.</summary>
        public IReadOnlyCollection<IDomainEvent> DomainEvents
        {
            get { return _domainEvents.AsReadOnly(); }
        }

        public bool IsTransient
        {
            get { return Id == 0; }
        }

        protected void Raise(IDomainEvent domainEvent)
        {
            if (domainEvent == null) throw new ArgumentNullException("domainEvent");
            _domainEvents.Add(domainEvent);
        }

        /// <summary>Called by the unit of work after events have been collected.</summary>
        public void ClearDomainEvents()
        {
            _domainEvents.Clear();
        }
    }
}
