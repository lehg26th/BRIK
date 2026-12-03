using System.Threading;
using System.Threading.Tasks;

namespace BRIK.Application.Abstractions
{
    /// <summary>
    /// Commits all changes made through the repositories of the current scope in one transaction,
    /// then dispatches the domain events raised by the saved entities.
    /// </summary>
    public interface IUnitOfWork
    {
        /// <summary>
        /// Commits, then dispatches domain events. Only throws when nothing was committed
        /// (validation, concurrency, database or cancellation errors). Once the commit succeeded,
        /// events are dispatched without cancellation and handler failures are only logged
        /// (System.Diagnostics.Trace), never thrown: the caller must not treat a committed change as failed.
        /// </summary>
        /// <exception cref="BRIK.Application.Common.UniqueConstraintViolationException">
        /// The commit violated a unique index/constraint (nothing was written). The original
        /// provider exception is kept as <see cref="System.Exception.InnerException"/>.
        /// </exception>
        /// <returns>Number of rows written.</returns>
        Task<int> SaveChangesAsync(CancellationToken cancellationToken);
    }
}
