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
                new RegisterRequest("  coder_01  ", "  Coder.01@Example.COM ", "example-pass-1", "example-pass-1", "127.0.0.1"),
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
                new RegisterRequest("Coder_01", "new@example.com", "example-pass-1", "example-pass-1", "127.0.0.1"),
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
                new RegisterRequest("second_user", "  TAKEN@Example.com ", "example-pass-1", "example-pass-1", "127.0.0.1"),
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
        [InlineData("", "a@b.com", "12345678", "12345678", AccountErrorCodes.UserNameInvalid)]
        [InlineData("ab", "a@b.com", "12345678", "12345678", AccountErrorCodes.UserNameInvalid)]
        [InlineData("bad name", "a@b.com", "12345678", "12345678", AccountErrorCodes.UserNameInvalid)]
        [InlineData("coder_01", "not-an-email", "12345678", "12345678", AccountErrorCodes.EmailInvalid)]
        [InlineData("coder_01", "a@b.com", "1234567", "1234567", AccountErrorCodes.PasswordInvalid)]
        [InlineData("coder_01", "a@b.com", "12345678", "12345679", AccountErrorCodes.PasswordMismatch)]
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
                new RegisterRequest(userName, email, password, confirmPassword, "127.0.0.1"),
                CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.Validation, result.Error.Type);
            Assert.Equal(expectedCode, result.Error.Code);
            Assert.Empty(users.Items);
            Assert.Equal(0, uow.SaveCount);
        }

        [Fact]
        public void PasswordLengthLimits_AreEightToOneHundredTwentyEight()
        {
            Assert.Equal(8, AccountService.MinPasswordLength);
            Assert.Equal(128, AccountService.MaxPasswordLength);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        [InlineData(6)]
        [InlineData(7)]
        [InlineData(129)]
        [InlineData(500)]
        public async Task RegisterAsync_WithPasswordLengthOutsideRange_ReturnsPasswordInvalidWithExactMessage(int length)
        {
            var users = new InMemoryUserRepository();
            var uow = new StubUnitOfWork();
            var service = CreateService(users, new StubPasswordHasher(), uow, new StubClock(DateTime.UtcNow));
            string password = new string('a', length);

            var result = await service.RegisterAsync(
                new RegisterRequest("coder_01", "coder@example.com", password, password, "127.0.0.1"),
                CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.Validation, result.Error.Type);
            Assert.Equal(AccountErrorCodes.PasswordInvalid, result.Error.Code);
            Assert.Equal("Mật khẩu phải có từ 8 đến 128 ký tự.", result.Error.Message);
            Assert.Empty(users.Items);
            Assert.Equal(0, uow.SaveCount);
        }

        [Theory]
        [InlineData(8)]
        [InlineData(9)]
        [InlineData(127)]
        [InlineData(128)]
        public async Task RegisterAsync_WithPasswordLengthInsideRange_Succeeds(int length)
        {
            var users = new InMemoryUserRepository();
            var uow = new StubUnitOfWork();
            var service = CreateService(users, new StubPasswordHasher(), uow, new StubClock(DateTime.UtcNow));
            string password = new string('a', length);

            var result = await service.RegisterAsync(
                new RegisterRequest("coder_01", "coder@example.com", password, password, "127.0.0.1"),
                CancellationToken.None);

            Assert.True(result.IsSuccess);
            Assert.Equal(1, uow.SaveCount);
            Assert.Equal("HASHED:" + password, Assert.Single(users.Items).PasswordHash);
        }

        [Fact]
        public async Task LoginAsync_WithLegacySixCharacterPassword_Succeeds()
        {
            var now = new DateTime(2026, 12, 3, 10, 0, 0, DateTimeKind.Utc);
            var users = new InMemoryUserRepository();
            users.Add(User.Register("old_user", "old@example.com", "HASHED:123456", now));
            var service = CreateService(users, new StubPasswordHasher(), new StubUnitOfWork(), new StubClock(now));

            var result = await service.LoginAsync(
                new LoginRequest("old_user", "123456", false, "127.0.0.1"),
                CancellationToken.None);

            Assert.True(result.IsSuccess);
            Assert.Equal("old_user", result.Value.UserName);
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

        [Theory]
        [InlineData("racer", "other@example.com")]
        [InlineData("other_name", "racer@example.com")]
        public async Task RegisterAsync_WhenSaveHitsUniqueConstraint_ReturnsConflictInsteadOfThrowing(
            string userName,
            string email)
        {
            var users = new InMemoryUserRepository();
            var uow = new StubUnitOfWork
            {
                ExceptionToThrow = new UniqueConstraintViolationException("duplicate key")
            };
            var service = CreateService(users, new StubPasswordHasher(), uow, new StubClock(DateTime.UtcNow));

            var result = await service.RegisterAsync(
                new RegisterRequest(userName, email, "example-pass-1", "example-pass-1", "127.0.0.1"),
                CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.Conflict, result.Error.Type);
            Assert.Equal(AccountErrorCodes.UserNameOrEmailTaken, result.Error.Code);
            Assert.Equal("Tên đăng nhập hoặc email đã được sử dụng.", result.Error.Message);
        }

        [Fact]
        public async Task RegisterAsync_WhenSaveThrowsOtherException_Propagates()
        {
            var uow = new StubUnitOfWork { ExceptionToThrow = new InvalidOperationException("boom") };
            var service = CreateService(
                new InMemoryUserRepository(), new StubPasswordHasher(), uow, new StubClock(DateTime.UtcNow));

            await Assert.ThrowsAsync<InvalidOperationException>(() => service.RegisterAsync(
                new RegisterRequest("coder_01", "a@b.com", "example-pass-1", "example-pass-1", "127.0.0.1"),
                CancellationToken.None));
        }

        [Fact]
        public async Task LoginAsync_TwentyFiveSuccessfulLoginsFromSameIp_AllSucceed()
        {
            var now = new DateTime(2026, 12, 3, 10, 0, 0, DateTimeKind.Utc);
            var clock = new StubClock(now);
            var users = new InMemoryUserRepository();
            users.Add(User.Register("coder_01", "coder@example.com", "HASHED:example-pass-1", now));
            var service = CreateService(users, new StubPasswordHasher(), new StubUnitOfWork(), clock);

            int succeeded = 0;
            for (int i = 0; i < 25; i++)
            {
                var result = await service.LoginAsync(
                    new LoginRequest("coder_01", "example-pass-1", false, "203.0.113.7"),
                    CancellationToken.None);
                if (result.IsSuccess) succeeded++;
            }

            Assert.Equal(25, succeeded);
        }

        [Fact]
        public async Task LoginAsync_AfterTwentyFailuresFromIp_BlocksNextAttemptEvenWithCorrectPassword()
        {
            var now = new DateTime(2026, 12, 3, 10, 0, 0, DateTimeKind.Utc);
            var clock = new StubClock(now);
            var users = new InMemoryUserRepository();
            users.Add(User.Register("coder_01", "coder@example.com", "HASHED:example-pass-1", now));
            var service = CreateService(users, new StubPasswordHasher(), new StubUnitOfWork(), clock);

            for (int i = 0; i < AccountService.MaxLoginAttemptsPerIp; i++)
            {
                await service.LoginAsync(
                    new LoginRequest("missing_user", "wrong-pass", false, "203.0.113.8"),
                    CancellationToken.None);
            }

            var blocked = await service.LoginAsync(
                new LoginRequest("coder_01", "example-pass-1", false, "203.0.113.8"),
                CancellationToken.None);

            Assert.True(blocked.IsFailure);
            Assert.Equal(ErrorType.RateLimited, blocked.Error.Type);
            Assert.Equal(AccountErrorCodes.RateLimited, blocked.Error.Code);

            var otherIp = await service.LoginAsync(
                new LoginRequest("coder_01", "example-pass-1", false, "203.0.113.9"),
                CancellationToken.None);
            Assert.True(otherIp.IsSuccess);
        }

        [Fact]
        public async Task LoginAsync_NineteenFailuresThenSuccess_IsNotBlockedAndOnlyNineteenSlotsStayUsed()
        {
            var now = new DateTime(2026, 12, 3, 10, 0, 0, DateTimeKind.Utc);
            var users = new InMemoryUserRepository();
            users.Add(User.Register("coder_01", "coder@example.com", "HASHED:example-pass-1", now));
            var service = CreateService(users, new StubPasswordHasher(), new StubUnitOfWork(), new StubClock(now));

            for (int i = 0; i < AccountService.MaxLoginAttemptsPerIp - 1; i++)
            {
                await service.LoginAsync(
                    new LoginRequest("missing_user", "wrong-pass", false, "203.0.113.10"),
                    CancellationToken.None);
            }

            var success = await service.LoginAsync(
                new LoginRequest("coder_01", "example-pass-1", false, "203.0.113.10"),
                CancellationToken.None);
            Assert.True(success.IsSuccess);

            var twentieth = await service.LoginAsync(
                new LoginRequest("missing_user", "wrong-pass", false, "203.0.113.10"),
                CancellationToken.None);
            Assert.Equal(AccountErrorCodes.InvalidCredentials, twentieth.Error.Code);

            var blocked = await service.LoginAsync(
                new LoginRequest("coder_01", "example-pass-1", false, "203.0.113.10"),
                CancellationToken.None);
            Assert.Equal(AccountErrorCodes.RateLimited, blocked.Error.Code);
        }

        [Fact]
        public async Task LoginAsync_WhenLimiterDenies_ReturnsRateLimitedWithoutVerifyingPassword()
        {
            var now = new DateTime(2026, 12, 3, 10, 0, 0, DateTimeKind.Utc);
            var users = new InMemoryUserRepository();
            users.Add(User.Register("coder_01", "coder@example.com", "HASHED:example-pass-1", now));
            var limiter = new RecordingRateLimiter { Allow = false };
            var hasher = new StubPasswordHasher();
            var uow = new StubUnitOfWork();
            var service = new AccountService(users, hasher, limiter, uow, new StubClock(now));

            var result = await service.LoginAsync(
                new LoginRequest("coder_01", "example-pass-1", false, " 198.51.100.4 "),
                CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(AccountErrorCodes.RateLimited, result.Error.Code);
            Assert.Equal(ErrorType.RateLimited, result.Error.Type);
            Assert.Equal(0, hasher.VerifyCount);
            Assert.Equal(0, uow.SaveCount);
            Assert.Empty(limiter.Released);
            var call = Assert.Single(limiter.Acquired);
            Assert.Equal("login:ip:198.51.100.4", call.Key);
            Assert.Equal(AccountService.MaxLoginAttemptsPerIp, call.Limit);
            Assert.Equal(AccountService.LoginIpWindow, call.Window);
        }

        [Fact]
        public async Task LoginAsync_WithUnknownUser_AcquiresOnceAndKeepsSlot()
        {
            var limiter = new RecordingRateLimiter();
            var service = CreateServiceWith(limiter, new InMemoryUserRepository());

            var result = await service.LoginAsync(
                new LoginRequest("missing", "wrong-pass", false, "198.51.100.5"), CancellationToken.None);

            Assert.Equal(AccountErrorCodes.InvalidCredentials, result.Error.Code);
            Assert.Equal(1, limiter.Acquired.Count);
            Assert.Equal("login:ip:198.51.100.5", limiter.Acquired[0].Key);
            Assert.Empty(limiter.Released);
        }

        [Fact]
        public async Task LoginAsync_WithWrongPassword_AcquiresOnceAndKeepsSlot()
        {
            var now = new DateTime(2026, 12, 3, 10, 0, 0, DateTimeKind.Utc);
            var users = new InMemoryUserRepository();
            users.Add(User.Register("coder_01", "coder@example.com", "HASHED:example-pass-1", now));
            var limiter = new RecordingRateLimiter();
            var service = CreateServiceWith(limiter, users);

            var result = await service.LoginAsync(
                new LoginRequest("coder_01", "wrong-pass", false, "198.51.100.5"), CancellationToken.None);

            Assert.Equal(AccountErrorCodes.InvalidCredentials, result.Error.Code);
            Assert.Equal(1, limiter.Acquired.Count);
            Assert.Empty(limiter.Released);
        }

        [Fact]
        public async Task LoginAsync_WithAdminLockedAccount_AcquiresOnceAndKeepsSlot()
        {
            var now = new DateTime(2026, 12, 3, 10, 0, 0, DateTimeKind.Utc);
            var users = new InMemoryUserRepository();
            var user = User.Register("coder_01", "coder@example.com", "HASHED:example-pass-1", now);
            user.Lock();
            users.Add(user);
            var limiter = new RecordingRateLimiter();
            var service = CreateServiceWith(limiter, users);

            var result = await service.LoginAsync(
                new LoginRequest("coder_01", "example-pass-1", false, "198.51.100.5"), CancellationToken.None);

            Assert.Equal(AccountErrorCodes.AccountLocked, result.Error.Code);
            Assert.Equal(1, limiter.Acquired.Count);
            Assert.Empty(limiter.Released);
        }

        [Fact]
        public async Task LoginAsync_WhenFifthWrongPasswordLocksAccount_AcquiresOnceAndKeepsSlot()
        {
            var now = new DateTime(2026, 12, 3, 10, 0, 0, DateTimeKind.Utc);
            var users = new InMemoryUserRepository();
            var user = User.Register("coder_01", "coder@example.com", "HASHED:example-pass-1", now);
            for (int i = 0; i < 4; i++) user.RegisterFailedLogin(now);
            users.Add(user);
            var limiter = new RecordingRateLimiter();
            var service = CreateServiceWith(limiter, users);

            var result = await service.LoginAsync(
                new LoginRequest("coder_01", "wrong-pass", false, "198.51.100.5"), CancellationToken.None);

            Assert.Equal(AccountErrorCodes.AccountLocked, result.Error.Code);
            Assert.Equal(1, limiter.Acquired.Count);
            Assert.Empty(limiter.Released);
        }

        [Theory]
        [InlineData("", "example-pass-1")]
        [InlineData("   ", "example-pass-1")]
        [InlineData("coder_01", "")]
        [InlineData(null, null)]
        public async Task LoginAsync_WithEmptyInput_AcquiresOnceAndKeepsSlot(string userName, string password)
        {
            var limiter = new RecordingRateLimiter();
            var service = CreateServiceWith(limiter, new InMemoryUserRepository());

            var result = await service.LoginAsync(
                new LoginRequest(userName, password, false, "198.51.100.5"), CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(AccountErrorCodes.InvalidCredentials, result.Error.Code);
            Assert.Equal(1, limiter.Acquired.Count);
            Assert.Empty(limiter.Released);
        }

        [Fact]
        public async Task LoginAsync_WithNullRequest_AcquiresOnceForUnknownIpAndKeepsSlot()
        {
            var limiter = new RecordingRateLimiter();
            var service = CreateServiceWith(limiter, new InMemoryUserRepository());

            var result = await service.LoginAsync(null, CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(1, limiter.Acquired.Count);
            Assert.Equal("login:ip:unknown", limiter.Acquired[0].Key);
            Assert.Empty(limiter.Released);
        }

        [Fact]
        public async Task LoginAsync_WithValidCredentials_AcquiresOnceAndReleasesThatSlotOnce()
        {
            var now = new DateTime(2026, 12, 3, 10, 0, 0, DateTimeKind.Utc);
            var users = new InMemoryUserRepository();
            users.Add(User.Register("coder_01", "coder@example.com", "HASHED:example-pass-1", now));
            var limiter = new RecordingRateLimiter();
            var service = CreateServiceWith(limiter, users);

            var result = await service.LoginAsync(
                new LoginRequest("coder_01", "example-pass-1", false, "198.51.100.5"), CancellationToken.None);

            Assert.True(result.IsSuccess);
            Assert.Equal(1, limiter.Acquired.Count);
            Assert.Equal("login:ip:198.51.100.5", limiter.Acquired[0].Key);
            Assert.Equal(new[] { "login:ip:198.51.100.5" }, limiter.Released.ToArray());
        }

        private static AccountService CreateService(
            IUserRepository users,
            IPasswordHasher hasher,
            IUnitOfWork uow,
            IClock clock)
        {
            return new AccountService(users, hasher, new MemoryRateLimiter(clock), uow, clock);
        }

        private static AccountService CreateServiceWith(RecordingRateLimiter limiter, IUserRepository users)
        {
            var clock = new StubClock(new DateTime(2026, 12, 3, 10, 0, 0, DateTimeKind.Utc));
            return new AccountService(users, new StubPasswordHasher(), limiter, new StubUnitOfWork(), clock);
        }

        private sealed class AcquireCall
        {
            public string Key { get; set; }
            public int Limit { get; set; }
            public TimeSpan Window { get; set; }
        }

        private sealed class RecordingRateLimiter : IRateLimiter
        {
            public readonly List<AcquireCall> Acquired = new List<AcquireCall>();
            public readonly List<string> Released = new List<string>();
            public bool Allow { get; set; } = true;

            public bool TryAcquire(string key, int limit, TimeSpan window)
            {
                Acquired.Add(new AcquireCall { Key = key, Limit = limit, Window = window });
                return Allow;
            }

            public void Release(string key)
            {
                Released.Add(key);
            }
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

            public Task<int> CountActiveAdminsAsync(DateTime nowUtc, CancellationToken cancellationToken)
            {
                return Task.FromResult(Items.Count(u => u.Role == Role.Admin && u.CanSignIn(nowUtc)));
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

            public int VerifyCount { get; private set; }

            public bool Verify(string password, string storedHash)
            {
                VerifyCount++;
                return storedHash == "HASHED:" + password;
            }
        }

        private sealed class StubUnitOfWork : IUnitOfWork
        {
            public int SaveCount { get; private set; }
            public Exception ExceptionToThrow { get; set; }

            public Task<int> SaveChangesAsync(CancellationToken cancellationToken)
            {
                if (ExceptionToThrow != null) throw ExceptionToThrow;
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
