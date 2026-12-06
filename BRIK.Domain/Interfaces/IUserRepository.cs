using System;
using System.Threading;
using System.Threading.Tasks;
using BRIK.Domain.Entities;

namespace BRIK.Domain.Interfaces
{
    /// <summary>
    /// Write-side access to the User aggregate. Returned entities are tracked: change them through
    /// their methods, then call IUnitOfWork.SaveChangesAsync. Lists/statistics use dedicated read queries.
    /// </summary>
    public interface IUserRepository
    {
        /// <returns>Null when not found.</returns>
        Task<User> GetByIdAsync(int id, CancellationToken cancellationToken);

        /// <summary>Login lookup (F-02). Comparison follows the database collation (case-insensitive by default).</summary>
        /// <returns>Null when not found.</returns>
        Task<User> GetByUserNameAsync(string userName, CancellationToken cancellationToken);

        /// <summary>BR-02 pre-check before Register; the unique index is only the safety net.</summary>
        Task<bool> ExistsByUserNameAsync(string userName, CancellationToken cancellationToken);

        /// <summary>BR-02 pre-check; <paramref name="email"/> is trimmed and lower-cased like User.Email.</summary>
        Task<bool> ExistsByEmailAsync(string email, CancellationToken cancellationToken);

        /// <summary>Counts active Admin accounts (Role == Admin &amp;&amp; !IsLocked &amp;&amp; not temporarily locked) for F-42 / GĐ-18 guard.</summary>
        Task<int> CountActiveAdminsAsync(DateTime nowUtc, CancellationToken cancellationToken);

        void Add(User user);
    }
}
