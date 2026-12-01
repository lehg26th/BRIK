using System;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Abstractions;
using BRIK.Domain.Common;

namespace BRIK.Infrastructure.Persistence
{
    /// <summary>
    /// Unit of Work over the scoped <see cref="AppDbContext"/> shared by all repositories of the request/job.
    /// Order: collect events → commit → clear events → dispatch. Events are cleared BEFORE dispatching,
    /// so a handler that saves through this same unit of work cannot re-dispatch them.
    /// After a successful commit nothing is thrown: dispatch ignores cancellation and handler failures
    /// are only traced, so the caller never reports a committed change as failed (documented trade-off).
    /// </summary>
    internal sealed class UnitOfWork : IUnitOfWork
    {
        private readonly AppDbContext _db;
        private readonly IDomainEventDispatcher _dispatcher;

        public UnitOfWork(AppDbContext db, IDomainEventDispatcher dispatcher)
        {
            if (db == null) throw new ArgumentNullException("db");
            if (dispatcher == null) throw new ArgumentNullException("dispatcher");
            _db = db;
            _dispatcher = dispatcher;
        }

        public async Task<int> SaveChangesAsync(CancellationToken cancellationToken)
        {
            var entitiesWithEvents = _db.ChangeTracker.Entries<BaseEntity>()
                                        .Select(e => e.Entity)
                                        .Where(e => e.DomainEvents.Count > 0)
                                        .ToList();
            var domainEvents = entitiesWithEvents.SelectMany(e => e.DomainEvents).ToList();

            // Throws DbUpdateConcurrencyException when Submission.RowVersion changed (worker claim).
            // No ConfigureAwait(false): the handlers below are resolved from the scope after this await.
            // HttpCurrentUser captures the principal when it is first created in the request, so a scoped
            // service created for the first time on a context-less continuation would see an anonymous user.
            var written = await _db.SaveChangesAsync(cancellationToken);

            foreach (var entity in entitiesWithEvents) entity.ClearDomainEvents();

            if (domainEvents.Count > 0)
            {
                try
                {
                    // Already committed: a cancelled request must not skip the handlers.
                    await _dispatcher.DispatchAsync(domainEvents, CancellationToken.None);
                }
                catch (Exception ex)
                {
                    Trace.TraceError("Domain event dispatch failed after commit ({0} event(s)): {1}",
                                     domainEvents.Count, ex);
                }
            }

            return written;
        }
    }
}
