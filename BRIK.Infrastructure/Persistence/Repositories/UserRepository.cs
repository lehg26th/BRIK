using System;
using System.Data.Entity;
using System.Threading;
using System.Threading.Tasks;
using BRIK.Domain.Entities;
using BRIK.Domain.Repositories;

namespace BRIK.Infrastructure.Persistence.Repositories
{
    internal sealed class UserRepository : IUserRepository
    {
        private readonly AppDbContext _db;

        public UserRepository(AppDbContext db)
        {
            if (db == null) throw new ArgumentNullException("db");
            _db = db;
        }

        public Task<User> GetByIdAsync(int id, CancellationToken cancellationToken)
        {
            return _db.Users.FirstOrDefaultAsync(u => u.Id == id, cancellationToken);
        }

        public Task<User> GetByUserNameAsync(string userName, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(userName)) return Task.FromResult<User>(null);

            var name = userName.Trim();
            return _db.Users.FirstOrDefaultAsync(u => u.UserName == name, cancellationToken);
        }

        public Task<bool> ExistsByUserNameAsync(string userName, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(userName)) return Task.FromResult(false);

            var name = userName.Trim();
            return _db.Users.AnyAsync(u => u.UserName == name, cancellationToken);
        }

        public Task<bool> ExistsByEmailAsync(string email, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(email)) return Task.FromResult(false);

            var normalized = email.Trim().ToLowerInvariant();   // same normalization as User.Email
            return _db.Users.AnyAsync(u => u.Email == normalized, cancellationToken);
        }

        public void Add(User user)
        {
            if (user == null) throw new ArgumentNullException("user");
            _db.Users.Add(user);
        }
    }
}
