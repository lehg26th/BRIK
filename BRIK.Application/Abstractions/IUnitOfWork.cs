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
        /// <returns>Number of rows written.</returns>
        Task<int> SaveChangesAsync(CancellationToken cancellationToken);
    }
}
