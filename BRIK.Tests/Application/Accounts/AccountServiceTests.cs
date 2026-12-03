using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Abstractions;
using BRIK.Application.Accounts;
using BRIK.Application.Common;
using BRIK.Domain.Entities;
using BRIK.Domain.Enums;
using BRIK.Domain.Interfaces;
using BRIK.Infrastructure.Security;
using Xunit;

namespace BRIK.Tests.Application.Accounts
{
    public sealed class AccountServiceTests
    {
        [Fact]
        public async Task RegisterAsync_WithValidInput_CreatesUserWithHashedPasswordAndSaves()
        {
            var users = new InMemoryUserRepository();
            var hasher = new StubPasswordHasher();
            var uow = new StubUnitOfWork();
            var clock = new StubClock(new DateTime(2026, 12, 2, 10, 0, 0, DateTimeKind.Utc));
            var service = CreateService(users, hasher, uow, clock);

            var result = await service.RegisterAsync(
                new RegisterRequest("  coder_01  ", "  Coder.01@Example.COM ", "example-pass-1", "example-pass-1"),
                CancellationToken.None);

            Assert.True(result.IsSuccess);
            Assert.Equal(1, uow.SaveCount);
            User saved = Assert.Single(users.Items);
            Assert.Equal("coder_01", saved.UserName);
            Assert.Equal("coder.01@example.com", saved.Email);
            Assert.Equal("HASHED:example-pass-1", saved.PasswordHash);
            Assert.Equal(Role.User, saved.Role);
            Assert.Equal(clock.UtcNow, saved.CreatedAt);
        }

        [Fact]
        public async Task RegisterAsync_WhenUserNameAlreadyExists_ReturnsConflict()
        {
            var users = new InMemoryUserRepository();
            var uow = new StubUnitOfWork();
            var now = new DateTime(2026, 12, 2, 10, 0, 0, DateTimeKind.Utc);
            users.Add(User.Register("coder_01", "other@example.com", "hash1", now));

            var service = CreateService(users, new StubPasswordHasher(), uow, new StubClock(now));

            var result = await service.RegisterAsync(
                new RegisterRequest("Coder_01", "new@example.com", "example-pass-1", "example-pass-1"),
                CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.Conflict, result.Error.Type);
            Assert.Equal(AccountErrorCodes.UserNameTaken, result.Error.Code);
            Assert.Equal(0, uow.SaveCount);
        }

        [Fact]
        public async Task RegisterAsync_WhenEmailAlreadyExists_ReturnsConflict()
        {
            var users = new InMemoryUserRepository();
            var uow = new StubUnitOfWork();
            var now = new DateTime(2026, 12, 2, 10, 0, 0, DateTimeKind.Utc);
            users.Add(User.Register("first_user", "taken@example.com", "hash1", now));

            var service = CreateService(users, new StubPasswordHasher(), uow, new StubClock(now));

            var result = await service.RegisterAsync(
                new RegisterRequest("second_user", "  TAKEN@Example.com ", "example-pass-1", "example-pass-1"),
                CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.Conflict, result.Error.Type);
            Assert.Equal(AccountErrorCodes.EmailTaken, result.Error.Code);
            Assert.Equal(0, uow.SaveCount);
        }

        [Fact]
        public async Task RegisterAsync_WithNullRequest_ReturnsValidationError()
        {
            var uow = new StubUnitOfWork();
            var service = CreateService(
                new InMemoryUserRepository(),
                new StubPasswordHasher(),
                uow,
                new StubClock(DateTime.UtcNow));

            var result = await service.RegisterAsync(null, CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.Validation, result.Error.Type);
            Assert.Equal(AccountErrorCodes.RequestRequired, result.Error.Code);
            Assert.Equal(0, uow.SaveCount);
        }

        [Theory]
        [InlineData("", "a@b.com", "123456", "123456", AccountErrorCodes.UserNameInvalid)]
        [InlineData("ab", "a@b.com", "123456", "123456", AccountErrorCodes.UserNameInvalid)]
        [InlineData("bad name", "a@b.com", "123456", "123456", AccountErrorCodes.UserNameInvalid)]
        [InlineData("coder_01", "not-an-email", "123456", "123456", AccountErrorCodes.EmailInvalid)]
        [InlineData("coder_01", "a@b.com", "12345", "12345", AccountErrorCodes.PasswordInvalid)]
        [InlineData("coder_01", "a@b.com", "123456", "123457", AccountErrorCodes.PasswordMismatch)]
        public async Task RegisterAsync_WithInvalidFields_ReturnsExpectedValidationError(
            string userName,
            string email,
            string password,
            string confirmPassword,
            string expectedCode)
        {
            var users = new InMemoryUserRepository();
            var uow = new StubUnitOfWork();
            var service = CreateService(users, new StubPasswordHasher(), uow, new StubClock(DateTime.UtcNow));

            var result = await service.RegisterAsync(
                new RegisterRequest(userName, email, password, confirmPassword),
                CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.Validation, result.Error.Type);
            Assert.Equal(expectedCode, result.Error.Code);
            Assert.Empty(users.Items);
            Assert.Equal(0, uow.SaveCount);
        }

        [Fact]
        public async Task LoginAsync_WithValidCredentials_SucceedsAndClearsFailedAttempts()
        {
            var now = new DateTime(2026, 12, 3, 10, 0, 0, DateTimeKind.Utc);
            var clock = new StubClock(now);
            var users = new InMemoryUserRepository();
            var uow = new StubUnitOfWork();
            var user = User.Register("coder_01", "coder@example.com", "HASHED:example-pass-1", now);
            user.RegisterFailedLogin(now.AddMinutes(-5));
            users.Add(user);

            var service = CreateService(users, new StubPasswordHasher(), uow, clock);
            var result = await service.LoginAsync(
                new LoginRequest("  coder_01 ", "example-pass-1", true, "127.0.0.1"),
                CancellationToken.None);

            Assert.True(result.IsSuccess);
            Assert.Equal("coder_01", result.Value.UserName);
            Assert.Equal(Role.User, result.Value.Role);
            Assert.True(result.Value.RememberMe);
            Assert.Equal(0, user.FailedLoginCount);
            Assert.Equal(1, uow.SaveCount);
        }

        [Fact]
        public async Task LoginAsync_AfterFiveWrongPasswords_LocksOutForFifteenMinutes()
        {
            var now = new DateTime(2026, 12, 3, 10, 0, 0, DateTimeKind.Utc);
            var clock = new StubClock(now);
            var users = new InMemoryUserRepository();
            var uow = new StubUnitOfWork();
            var user = User.Register("coder_01", "coder@example.com", "HASHED:example-pass-1", now);
            users.Add(user);

            var service = CreateService(users, new StubPasswordHasher(), uow, clock);

            for (int i = 0; i < 4; i++)
            {
                var wrong = await service.LoginAsync(
                    new LoginRequest("coder_01", "wrong-pass", false, "10.0.0.1"),
                    CancellationToken.None);
                Assert.True(wrong.IsFailure);
                Assert.Equal(AccountErrorCodes.InvalidCredentials, wrong.Error.Code);
            }

            var fifth = await service.LoginAsync(
                new LoginRequest("coder_01", "wrong-pass", false, "10.0.0.1"),
                CancellationToken.None);
            Assert.True(fifth.IsFailure);
            Assert.Equal(AccountErrorCodes.AccountLocked, fifth.Error.Code);
            Assert.True(user.IsTemporarilyLocked(now));

            var duringLockout = await service.LoginAsync(
                new LoginRequest("coder_01", "example-pass-1", false, "10.0.0.1"),
                CancellationToken.None);
            Assert.True(duringLockout.IsFailure);
            Assert.Equal(AccountErrorCodes.AccountLocked, duringLockout.Error.Code);

            clock.UtcNow = now.AddMinutes(15).AddSeconds(1);
            var afterLockout = await service.LoginAsync(
                new LoginRequest("coder_01", "example-pass-1", false, "10.0.0.1"),
                CancellationToken.None);
            Assert.True(afterLockout.IsSuccess);
        }

        [Fact]
        public async Task LoginAsync_WhenAdminLocked_ReturnsAccountLocked()
        {
            var now = new DateTime(2026, 12, 3, 10, 0, 0, DateTimeKind.Utc);
            var users = new InMemoryUserRepository();
            var user = User.Register("coder_01", "coder@example.com", "HASHED:example-pass-1", now);
            user.Lock();
            users.Add(user);

            var service = CreateService(users, new StubPasswordHasher(), new StubUnitOfWork(), new StubClock(now));
            var result = await service.LoginAsync(
                new LoginRequest("coder_01", "example-pass-1", false, "127.0.0.1"),
                CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(AccountErrorCodes.AccountLocked, result.Error.Code);
        }

        [Fact]
        public async Task LoginAsync_WhenIpRateLimitExceeded_ReturnsRateLimited()
        {
            var now = new DateTime(2026, 12, 3, 10, 0, 0, DateTimeKind.Utc);
            var clock = new StubClock(now);
            var service = CreateService(new InMemoryUserRepository(), new StubPasswordHasher(), new StubUnitOfWork(), clock);

            for (int i = 0; i < AccountService.MaxLoginAttemptsPerIp; i++)
            {
                var attempt = await service.LoginAsync(
                    new LoginRequest("missing", "wrong-pass", false, "192.168.1.50"),
                    CancellationToken.None);
                Assert.Equal(AccountErrorCodes.InvalidCredentials, attempt.Error.Code);
            }

            var blocked = await service.LoginAsync(
                new LoginRequest("missing", "wrong-pass", false, "192.168.1.50"),
                CancellationToken.None);
            Assert.True(blocked.IsFailure);
            Assert.Equal(ErrorType.RateLimited, blocked.Error.Type);
            Assert.Equal(AccountErrorCodes.RateLimited, blocked.Error.Code);
        }

        private static AccountService CreateService(
            IUserRepository users,
            IPasswordHasher hasher,
            IUnitOfWork uow,
            IClock clock)
        {
            return new AccountService(users, hasher, new MemoryRateLimiter(clock), uow, clock);
        }

        private sealed class InMemoryUserRepository : IUserRepository
        {
            public readonly List<User> Items = new List<User>();

            public Task<User> GetByIdAsync(int id, CancellationToken cancellationToken)
            {
                return Task.FromResult(Items.FirstOrDefault(u => u.Id == id));
            }

            public Task<User> GetByUserNameAsync(string userName, CancellationToken cancellationToken)
            {
                return Task.FromResult(Items.FirstOrDefault(
                    u => string.Equals(u.UserName, userName, StringComparison.OrdinalIgnoreCase)));
            }

            public Task<bool> ExistsByUserNameAsync(string userName, CancellationToken cancellationToken)
            {
                bool exists = Items.Any(u => string.Equals(u.UserName, userName, StringComparison.OrdinalIgnoreCase));
                return Task.FromResult(exists);
            }

            public Task<bool> ExistsByEmailAsync(string email, CancellationToken cancellationToken)
            {
                bool exists = Items.Any(u => string.Equals(u.Email, email, StringComparison.OrdinalIgnoreCase));
                return Task.FromResult(exists);
            }

            public void Add(User user)
            {
                Items.Add(user);
            }
        }

        private sealed class StubPasswordHasher : IPasswordHasher
        {
            public string Hash(string password)
            {
                return "HASHED:" + password;
            }

            public bool Verify(string password, string storedHash)
            {
                return storedHash == "HASHED:" + password;
            }
        }

        private sealed class StubUnitOfWork : IUnitOfWork
        {
            public int SaveCount { get; private set; }

            public Task<int> SaveChangesAsync(CancellationToken cancellationToken)
            {
                SaveCount++;
                return Task.FromResult(1);
            }
        }

        private sealed class StubClock : IClock
        {
            public StubClock(DateTime utcNow)
            {
                UtcNow = utcNow;
            }

            public DateTime UtcNow { get; set; }
        }
    }
}
