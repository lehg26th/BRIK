using System;
using System.Data.Entity.Infrastructure;
using System.Data.SqlClient;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Abstractions;
using BRIK.Application.Common;
using BRIK.Domain.Common;

namespace BRIK.Infrastructure.Persistence
{
    /// <summary>
    /// Unit of Work over the scoped <see cref="AppDbContext"/> shared by all repositories of the request/job.
    /// Order: collect events → commit → clear events → dispatch. Events are cleared BEFORE dispatching,
    /// so a handler that saves through this same unit of work cannot re-dispatch them.
    /// After a successful commit nothing is thrown: dispatch ignores cancellation and handler failures
    /// are only traced, so the caller never reports a committed change as failed (documented trade-off).
    /// A unique index/constraint violation (SQL Server error 2601/2627) is translated to
    /// <see cref="UniqueConstraintViolationException"/> so use cases can report a Conflict without EF/SqlClient.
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
            int written;
            try
            {
                written = await _db.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException ex) when (IsUniqueConstraintViolation(ex))
            {
                throw new UniqueConstraintViolationException(
                    "The changes violate a unique index or constraint.", ex);
            }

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

        /// <summary>SQL Server: 2601 = duplicate key in unique index, 2627 = unique/primary key constraint.</summary>
        private static bool IsUniqueConstraintViolation(Exception exception)
        {
            for (Exception current = exception; current != null; current = current.InnerException)
            {
                var sql = current as SqlException;
                if (sql == null)
                {
                    continue;
                }

                foreach (SqlError error in sql.Errors)
                {
                    if (error.Number == 2601 || error.Number == 2627)
                    {
                        return true;
                    }
                }
            }

            return false;
        }
    }
}
