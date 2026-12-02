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
            var service = new AccountService(users, hasher, uow, clock);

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

            var service = new AccountService(users, new StubPasswordHasher(), uow, new StubClock(now));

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

            var service = new AccountService(users, new StubPasswordHasher(), uow, new StubClock(now));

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
            var service = new AccountService(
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
            var service = new AccountService(users, new StubPasswordHasher(), uow, new StubClock(DateTime.UtcNow));

            var result = await service.RegisterAsync(
                new RegisterRequest(userName, email, password, confirmPassword),
                CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.Validation, result.Error.Type);
            Assert.Equal(expectedCode, result.Error.Code);
            Assert.Empty(users.Items);
            Assert.Equal(0, uow.SaveCount);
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

            public DateTime UtcNow { get; private set; }
        }
    }
}
