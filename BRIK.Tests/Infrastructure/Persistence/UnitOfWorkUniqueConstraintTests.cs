using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Abstractions;
using BRIK.Application.Common;
using BRIK.Domain.Common;
using BRIK.Domain.Entities;
using BRIK.Infrastructure.Persistence;
using Xunit;

namespace BRIK.Tests.Infrastructure.Persistence
{
    [Collection(DatabaseCollection.Name)]
    [Trait("Category", "Database")]
    public class UnitOfWorkUniqueConstraintTests
    {
        private static readonly System.DateTime Now = DatabaseFixture.Now;
        private readonly DatabaseFixture _fx;

        public UnitOfWorkUniqueConstraintTests(DatabaseFixture fx)
        {
            _fx = fx;
        }

        [Fact]
        public async Task SaveChangesAsync_DuplicateUserName_ThrowsUniqueConstraintViolationException()
        {
            var first = DatabaseFixture.NewUser();
            _fx.SaveUser(first);
            var duplicate = User.Register(first.UserName, DatabaseFixture.Unique("e") + "@example.com", "h", Now);

            using (var db = _fx.CreateContext())
            {
                db.Users.Add(duplicate);
                var uow = new UnitOfWork(db, new NoOpDispatcher());

                await Assert.ThrowsAsync<UniqueConstraintViolationException>(
                    () => uow.SaveChangesAsync(CancellationToken.None));
            }
        }

        [Fact]
        public async Task SaveChangesAsync_DuplicateEmail_ThrowsUniqueConstraintViolationException()
        {
            var first = DatabaseFixture.NewUser();
            _fx.SaveUser(first);
            var duplicate = User.Register(DatabaseFixture.Unique("u"), first.Email, "h", Now);

            using (var db = _fx.CreateContext())
            {
                db.Users.Add(duplicate);
                var uow = new UnitOfWork(db, new NoOpDispatcher());

                await Assert.ThrowsAsync<UniqueConstraintViolationException>(
                    () => uow.SaveChangesAsync(CancellationToken.None));
            }
        }

        [Fact]
        public async Task SaveChangesAsync_WithoutDuplicates_Succeeds()
        {
            var user = DatabaseFixture.NewUser();

            using (var db = _fx.CreateContext())
            {
                db.Users.Add(user);
                var uow = new UnitOfWork(db, new NoOpDispatcher());

                int written = await uow.SaveChangesAsync(CancellationToken.None);

                Assert.Equal(1, written);
            }
        }

        private sealed class NoOpDispatcher : IDomainEventDispatcher
        {
            public Task DispatchAsync(IEnumerable<IDomainEvent> domainEvents, CancellationToken cancellationToken)
            {
                return Task.CompletedTask;
            }
        }
    }
}
