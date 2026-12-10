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
using BRIK.Tests.TestUtilities;
using Xunit;

namespace BRIK.Tests.Application.Accounts
{
    public sealed class AccountProfileServiceTests
    {
        private static readonly DateTime Now = new DateTime(2026, 12, 4, 8, 0, 0, DateTimeKind.Utc);

        [Fact]
        public async Task GetCurrentProfileAsync_Unauthenticated_ReturnsForbidden()
        {
            var store = new StubProfileReadStore();
            var service = CreateService(new StubCurrentUser(), new InMemoryUsers(), store, new StubHasher(), new StubUow());

            Result<UserProfileDto> result = await service.GetCurrentProfileAsync(CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.Forbidden, result.Error.Type);
            Assert.Equal(0, store.ProfileCallCount);
        }

        [Fact]
        public async Task GetCurrentProfileAsync_Authenticated_ReturnsOwnProfileOnly()
        {
            var expected = new UserProfileDto
            {
                UserId = 42,
                UserName = "alice",
                Email = "alice@example.com",
                Role = Role.User,
                CreatedAt = Now,
                TotalPoints = 4,
                SolvedTotal = 3,
                TotalProblems = 26,
                EasySolved = 2,
                EasyTotal = 13,
                MediumSolved = 1,
                MediumTotal = 10,
                HardSolved = 0,
                HardTotal = 3,
                TotalSubmissions = 4,
                AcceptedSubmissions = 3
            };
            var store = new StubProfileReadStore { Profile = expected };
            var service = CreateService(
                new StubCurrentUser { IsAuthenticated = true, UserId = 42, UserName = "alice" },
                new InMemoryUsers(),
                store,
                new StubHasher(),
                new StubUow());

            Result<UserProfileDto> result = await service.GetCurrentProfileAsync(CancellationToken.None);

            Assert.True(result.IsSuccess);
            Assert.Same(expected, result.Value);
            Assert.Equal(42, store.LastProfileUserId);
            Assert.Equal(75.0, result.Value.AcceptanceRatePercent);
        }

        [Fact]
        public async Task GetCurrentProfileAsync_MissingUser_ReturnsNotFound()
        {
            var store = new StubProfileReadStore { Profile = null };
            var service = CreateService(
                new StubCurrentUser { IsAuthenticated = true, UserId = 99 },
                new InMemoryUsers(),
                store,
                new StubHasher(),
                new StubUow());

            Result<UserProfileDto> result = await service.GetCurrentProfileAsync(CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.NotFound, result.Error.Type);
        }

        [Fact]
        public async Task ChangePasswordAsync_ValidInput_UpdatesHashAndSaves()
        {
            User alice = User.Register("alice", "alice@example.com", "HASH:oldpass123", Now);
            var users = new InMemoryUsers();
            users.AddWithId(7, alice);
            var hasher = new StubHasher();
            var uow = new StubUow();
            var service = CreateService(
                new StubCurrentUser { IsAuthenticated = true, UserId = 7, UserName = "alice" },
                users,
                new StubProfileReadStore(),
                hasher,
                uow);

            Result result = await service.ChangePasswordAsync(
                new ChangePasswordRequest("oldpass123", "new<pass>456", "new<pass>456"),
                CancellationToken.None);

            Assert.True(result.IsSuccess);
            Assert.Equal(1, uow.SaveCount);
            Assert.Equal("HASH:new<pass>456", alice.PasswordHash);
            Assert.False(hasher.Verify("oldpass123", alice.PasswordHash));
            Assert.True(hasher.Verify("new<pass>456", alice.PasswordHash));
        }

        [Fact]
        public async Task ChangePasswordAsync_WrongCurrentPassword_ReturnsExactMessageAndDoesNotSave()
        {
            User alice = User.Register("alice", "alice@example.com", "HASH:oldpass123", Now);
            var users = new InMemoryUsers();
            users.AddWithId(7, alice);
            var uow = new StubUow();
            var service = CreateService(
                new StubCurrentUser { IsAuthenticated = true, UserId = 7, UserName = "alice" },
                users,
                new StubProfileReadStore(),
                new StubHasher(),
                uow);

            Result result = await service.ChangePasswordAsync(
                new ChangePasswordRequest("wrong-current", "newpass123", "newpass123"),
                CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.Validation, result.Error.Type);
            Assert.Equal(AccountErrorCodes.CurrentPasswordWrong, result.Error.Code);
            Assert.Equal("Mật khẩu hiện tại không đúng.", result.Error.Message);
            Assert.Equal(0, uow.SaveCount);
            Assert.Equal("HASH:oldpass123", alice.PasswordHash);
        }

        [Theory]
        [InlineData("short7")]
        [InlineData("")]
        public async Task ChangePasswordAsync_NewPasswordTooShort_ReturnsValidationError(string badNewPassword)
        {
            User alice = User.Register("alice", "alice@example.com", "HASH:oldpass123", Now);
            var users = new InMemoryUsers();
            users.AddWithId(7, alice);
            var uow = new StubUow();
            var service = CreateService(
                new StubCurrentUser { IsAuthenticated = true, UserId = 7 },
                users,
                new StubProfileReadStore(),
                new StubHasher(),
                uow);

            Result result = await service.ChangePasswordAsync(
                new ChangePasswordRequest("oldpass123", badNewPassword, badNewPassword),
                CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(AccountErrorCodes.PasswordInvalid, result.Error.Code);
            Assert.Equal(0, uow.SaveCount);
        }

        [Fact]
        public async Task ChangePasswordAsync_ConfirmMismatch_ReturnsValidationError()
        {
            User alice = User.Register("alice", "alice@example.com", "HASH:oldpass123", Now);
            var users = new InMemoryUsers();
            users.AddWithId(7, alice);
            var uow = new StubUow();
            var service = CreateService(
                new StubCurrentUser { IsAuthenticated = true, UserId = 7 },
                users,
                new StubProfileReadStore(),
                new StubHasher(),
                uow);

            Result result = await service.ChangePasswordAsync(
                new ChangePasswordRequest("oldpass123", "newpass123", "different123"),
                CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(AccountErrorCodes.PasswordMismatch, result.Error.Code);
            Assert.Equal(0, uow.SaveCount);
        }

        [Fact]
        public async Task ChangePasswordAsync_Unauthenticated_ReturnsForbidden()
        {
            var uow = new StubUow();
            var service = CreateService(
                new StubCurrentUser { IsAuthenticated = false },
                new InMemoryUsers(),
                new StubProfileReadStore(),
                new StubHasher(),
                uow);

            Result result = await service.ChangePasswordAsync(
                new ChangePasswordRequest("oldpass123", "newpass123", "newpass123"),
                CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.Forbidden, result.Error.Type);
            Assert.Equal(0, uow.SaveCount);
        }

        [Fact]
        public async Task ChangePasswordAsync_LockedAccount_ReturnsForbidden()
        {
            User bob = User.Register("bob", "bob@example.com", "HASH:oldpass123", Now);
            bob.Lock();
            var users = new InMemoryUsers();
            users.AddWithId(8, bob);
            var uow = new StubUow();
            var service = CreateService(
                new StubCurrentUser { IsAuthenticated = true, UserId = 8, UserName = "bob" },
                users,
                new StubProfileReadStore(),
                new StubHasher(),
                uow);

            Result result = await service.ChangePasswordAsync(
                new ChangePasswordRequest("oldpass123", "newpass123", "newpass123"),
                CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.Forbidden, result.Error.Type);
            Assert.Equal(0, uow.SaveCount);
        }

        [Fact]
        public async Task GetActiveUserStateAsync_NonPositiveUserId_ReturnsNullWithoutQueryingStore()
        {
            var store = new StubProfileReadStore();
            var service = CreateService(new StubCurrentUser(), new InMemoryUsers(), store, new StubHasher(), new StubUow());

            ActiveUserStateDto state = await service.GetActiveUserStateAsync(0, CancellationToken.None);

            Assert.Null(state);
            Assert.Equal(0, store.StateCallCount);
        }

        [Fact]
        public void CalculateBestStreakDays_NullOrEmpty_ReturnsZero()
        {
            Assert.Equal(0, UserProfileDto.CalculateBestStreakDays(null));
            Assert.Equal(0, UserProfileDto.CalculateBestStreakDays(new DateTime[0]));
        }

        [Fact]
        public void CalculateBestStreakDays_SameDayMultipleTimestamps_ReturnsOne()
        {
            var dates = new[]
            {
                new DateTime(2026, 12, 1, 1, 0, 0, DateTimeKind.Utc),
                new DateTime(2026, 12, 1, 12, 30, 0, DateTimeKind.Utc),
                new DateTime(2026, 12, 1, 23, 59, 59, DateTimeKind.Utc)
            };

            Assert.Equal(1, UserProfileDto.CalculateBestStreakDays(dates));
        }

        [Fact]
        public void CalculateBestStreakDays_UnsortedWithGapsAndCalendarBoundaries_ReturnsLongestConsecutiveRun()
        {
            var dates = new[]
            {
                // 4-day streak across year boundary (unsorted, with same-day duplicate)
                new DateTime(2026, 1, 2, 10, 0, 0, DateTimeKind.Utc),
                new DateTime(2025, 12, 30, 8, 0, 0, DateTimeKind.Utc),
                new DateTime(2025, 12, 31, 20, 0, 0, DateTimeKind.Utc),
                new DateTime(2026, 1, 1, 9, 0, 0, DateTimeKind.Utc),
                new DateTime(2026, 1, 1, 18, 0, 0, DateTimeKind.Utc),
                // 3-day streak across leap day
                new DateTime(2024, 2, 28, 7, 0, 0, DateTimeKind.Utc),
                new DateTime(2024, 2, 29, 7, 0, 0, DateTimeKind.Utc),
                new DateTime(2024, 3, 1, 7, 0, 0, DateTimeKind.Utc),
                // Trailing 2-day streak
                new DateTime(2026, 12, 3, 12, 0, 0, DateTimeKind.Utc),
                new DateTime(2026, 12, 4, 12, 0, 0, DateTimeKind.Utc)
            };

            Assert.Equal(4, UserProfileDto.CalculateBestStreakDays(dates));
        }

        [Fact]
        public async Task UpdateProfileAsync_ValidNewUserNameAndEmail_UpdatesSavesAndReturnsDto()
        {
            User alice = User.Register("alice", "alice@example.com", "HASH:oldpass123", Now);
            var users = new InMemoryUsers();
            users.AddWithId(7, alice);
            var uow = new StubUow();
            var service = CreateService(
                new StubCurrentUser { IsAuthenticated = true, UserId = 7, UserName = "alice" },
                users,
                new StubProfileReadStore(),
                new StubHasher(),
                uow);

            Result<AuthenticatedUserDto> result = await service.UpdateProfileAsync(
                new UpdateProfileRequest("  alice_2 ", "  Alice.2@Example.com ", "oldpass123"),
                CancellationToken.None);

            Assert.True(result.IsSuccess);
            Assert.Equal(1, uow.SaveCount);
            Assert.Equal("alice_2", alice.UserName);
            Assert.Equal("alice.2@example.com", alice.Email);
            Assert.Equal(7, result.Value.Id);
            Assert.Equal("alice_2", result.Value.UserName);
            Assert.Equal(Role.User, result.Value.Role);
        }

        [Fact]
        public async Task UpdateProfileAsync_CaseOnlyUserNameChange_DoesNotSelfConflict()
        {
            User alice = User.Register("alice", "alice@example.com", "HASH:oldpass123", Now);
            var users = new InMemoryUsers();
            users.AddWithId(7, alice);
            var uow = new StubUow();
            var service = CreateService(
                new StubCurrentUser { IsAuthenticated = true, UserId = 7, UserName = "alice" },
                users,
                new StubProfileReadStore(),
                new StubHasher(),
                uow);

            Result<AuthenticatedUserDto> result = await service.UpdateProfileAsync(
                new UpdateProfileRequest("Alice", "ALICE@example.com", "oldpass123"),
                CancellationToken.None);

            Assert.True(result.IsSuccess);
            Assert.Equal(1, uow.SaveCount);
            Assert.Equal("Alice", alice.UserName);
            Assert.Equal("alice@example.com", alice.Email);
        }

        [Fact]
        public async Task UpdateProfileAsync_WrongCurrentPassword_ReturnsValidationErrorWithoutSaving()
        {
            User alice = User.Register("alice", "alice@example.com", "HASH:oldpass123", Now);
            var users = new InMemoryUsers();
            users.AddWithId(7, alice);
            var uow = new StubUow();
            var service = CreateService(
                new StubCurrentUser { IsAuthenticated = true, UserId = 7, UserName = "alice" },
                users,
                new StubProfileReadStore(),
                new StubHasher(),
                uow);

            Result<AuthenticatedUserDto> result = await service.UpdateProfileAsync(
                new UpdateProfileRequest("alice_2", "alice2@example.com", "wrong-pass"),
                CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.Validation, result.Error.Type);
            Assert.Equal(AccountErrorCodes.CurrentPasswordWrong, result.Error.Code);
            Assert.Equal("Mật khẩu hiện tại không đúng.", result.Error.Message);
            Assert.Equal(0, uow.SaveCount);
            Assert.Equal("alice", alice.UserName);
        }

        [Theory]
        [InlineData("ab", "alice@example.com", AccountErrorCodes.UserNameInvalid)]
        [InlineData("bad name!", "alice@example.com", AccountErrorCodes.UserNameInvalid)]
        [InlineData("alice", "not-an-email", AccountErrorCodes.EmailInvalid)]
        [InlineData("alice", "bad<@example.com", AccountErrorCodes.EmailInvalid)]
        public async Task UpdateProfileAsync_InvalidFormat_ReturnsValidationErrorWithoutSaving(
            string badUserName,
            string badEmail,
            string expectedCode)
        {
            User alice = User.Register("alice", "alice@example.com", "HASH:oldpass123", Now);
            var users = new InMemoryUsers();
            users.AddWithId(7, alice);
            var uow = new StubUow();
            var service = CreateService(
                new StubCurrentUser { IsAuthenticated = true, UserId = 7, UserName = "alice" },
                users,
                new StubProfileReadStore(),
                new StubHasher(),
                uow);

            Result<AuthenticatedUserDto> result = await service.UpdateProfileAsync(
                new UpdateProfileRequest(badUserName, badEmail, "oldpass123"),
                CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.Validation, result.Error.Type);
            Assert.Equal(expectedCode, result.Error.Code);
            Assert.Equal(0, uow.SaveCount);
        }

        [Fact]
        public async Task UpdateProfileAsync_DuplicateUserName_ReturnsConflictWithoutSaving()
        {
            User alice = User.Register("alice", "alice@example.com", "HASH:oldpass123", Now);
            User bob = User.Register("bob", "bob@example.com", "HASH:bobpass123", Now);
            var users = new InMemoryUsers();
            users.AddWithId(7, alice);
            users.AddWithId(8, bob);
            var uow = new StubUow();
            var service = CreateService(
                new StubCurrentUser { IsAuthenticated = true, UserId = 7, UserName = "alice" },
                users,
                new StubProfileReadStore(),
                new StubHasher(),
                uow);

            Result<AuthenticatedUserDto> result = await service.UpdateProfileAsync(
                new UpdateProfileRequest("BOB", "alice@example.com", "oldpass123"),
                CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.Conflict, result.Error.Type);
            Assert.Equal(AccountErrorCodes.UserNameTaken, result.Error.Code);
            Assert.Equal(0, uow.SaveCount);
        }

        [Fact]
        public async Task UpdateProfileAsync_DuplicateEmail_ReturnsConflictWithoutSaving()
        {
            User alice = User.Register("alice", "alice@example.com", "HASH:oldpass123", Now);
            User bob = User.Register("bob", "bob@example.com", "HASH:bobpass123", Now);
            var users = new InMemoryUsers();
            users.AddWithId(7, alice);
            users.AddWithId(8, bob);
            var uow = new StubUow();
            var service = CreateService(
                new StubCurrentUser { IsAuthenticated = true, UserId = 7, UserName = "alice" },
                users,
                new StubProfileReadStore(),
                new StubHasher(),
                uow);

            Result<AuthenticatedUserDto> result = await service.UpdateProfileAsync(
                new UpdateProfileRequest("alice", "BOB@example.com", "oldpass123"),
                CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.Conflict, result.Error.Type);
            Assert.Equal(AccountErrorCodes.EmailTaken, result.Error.Code);
            Assert.Equal(0, uow.SaveCount);
        }

        [Fact]
        public async Task UpdateProfileAsync_UniqueConstraintRace_ReturnsConflict()
        {
            User alice = User.Register("alice", "alice@example.com", "HASH:oldpass123", Now);
            var users = new InMemoryUsers();
            users.AddWithId(7, alice);
            var uow = new StubUow { ExceptionToThrow = new UniqueConstraintViolationException("IX_Email", new Exception("dup")) };
            var service = CreateService(
                new StubCurrentUser { IsAuthenticated = true, UserId = 7, UserName = "alice" },
                users,
                new StubProfileReadStore(),
                new StubHasher(),
                uow);

            Result<AuthenticatedUserDto> result = await service.UpdateProfileAsync(
                new UpdateProfileRequest("alice_2", "alice2@example.com", "oldpass123"),
                CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.Conflict, result.Error.Type);
            Assert.Equal(AccountErrorCodes.UserNameOrEmailTaken, result.Error.Code);
        }

        [Fact]
        public async Task UpdateProfileAsync_LockedOrUnauthenticated_ReturnsForbidden()
        {
            var anonService = CreateService(
                new StubCurrentUser { IsAuthenticated = false },
                new InMemoryUsers(),
                new StubProfileReadStore(),
                new StubHasher(),
                new StubUow());

            Result<AuthenticatedUserDto> anonResult = await anonService.UpdateProfileAsync(
                new UpdateProfileRequest("alice_2", "alice2@example.com", "oldpass123"),
                CancellationToken.None);

            Assert.True(anonResult.IsFailure);
            Assert.Equal(ErrorType.Forbidden, anonResult.Error.Type);

            User bob = User.Register("bob", "bob@example.com", "HASH:oldpass123", Now);
            bob.Lock();
            var users = new InMemoryUsers();
            users.AddWithId(8, bob);
            var lockedService = CreateService(
                new StubCurrentUser { IsAuthenticated = true, UserId = 8, UserName = "bob" },
                users,
                new StubProfileReadStore(),
                new StubHasher(),
                new StubUow());

            Result<AuthenticatedUserDto> lockedResult = await lockedService.UpdateProfileAsync(
                new UpdateProfileRequest("bob_2", "bob2@example.com", "oldpass123"),
                CancellationToken.None);

            Assert.True(lockedResult.IsFailure);
            Assert.Equal(ErrorType.Forbidden, lockedResult.Error.Type);
        }

        private static AccountProfileService CreateService(
            ICurrentUser currentUser,
            IUserRepository users,
            IAccountProfileReadStore store,
            IPasswordHasher hasher,
            IUnitOfWork uow)
        {
            return new AccountProfileService(currentUser, users, store, hasher, uow);
        }

        private sealed class StubCurrentUser : ICurrentUser
        {
            public bool IsAuthenticated { get; set; }
            public int? UserId { get; set; }
            public string UserName { get; set; }
            public bool IsAdmin { get; set; }
        }

        private sealed class StubHasher : IPasswordHasher
        {
            public string Hash(string password) { return "HASH:" + password; }
            public bool Verify(string password, string hash) { return string.Equals("HASH:" + password, hash, StringComparison.Ordinal); }
        }

        private sealed class StubUow : IUnitOfWork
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

        private sealed class StubProfileReadStore : IAccountProfileReadStore
        {
            public UserProfileDto Profile { get; set; }
            public ActiveUserStateDto State { get; set; }
            public int ProfileCallCount { get; private set; }
            public int StateCallCount { get; private set; }
            public int LastProfileUserId { get; private set; }

            public Task<UserProfileDto> GetProfileAsync(int userId, CancellationToken cancellationToken)
            {
                ProfileCallCount++;
                LastProfileUserId = userId;
                return Task.FromResult(Profile);
            }

            public Task<ActiveUserStateDto> GetActiveUserStateAsync(int userId, CancellationToken cancellationToken)
            {
                StateCallCount++;
                return Task.FromResult(State);
            }
        }

        private sealed class InMemoryUsers : IUserRepository
        {
            private readonly Dictionary<int, User> _byId = new Dictionary<int, User>();

            public void AddWithId(int id, User user) { _byId[id] = user.WithId(id); }
            public Task<User> GetByIdAsync(int id, CancellationToken cancellationToken)
            {
                User u;
                return Task.FromResult(_byId.TryGetValue(id, out u) ? u : null);
            }
            public Task<User> GetByUserNameAsync(string userName, CancellationToken cancellationToken)
            {
                return Task.FromResult(_byId.Values.FirstOrDefault(u => string.Equals(u.UserName, userName, StringComparison.OrdinalIgnoreCase)));
            }
            public Task<bool> ExistsByUserNameAsync(string userName, CancellationToken cancellationToken)
            {
                string trimmed = (userName ?? string.Empty).Trim();
                return Task.FromResult(_byId.Values.Any(u => string.Equals(u.UserName, trimmed, StringComparison.OrdinalIgnoreCase)));
            }
            public Task<bool> ExistsByEmailAsync(string email, CancellationToken cancellationToken)
            {
                string normalized = (email ?? string.Empty).Trim().ToLowerInvariant();
                return Task.FromResult(_byId.Values.Any(u => string.Equals(u.Email, normalized, StringComparison.OrdinalIgnoreCase)));
            }
            public Task<int> CountActiveAdminsAsync(DateTime nowUtc, CancellationToken cancellationToken)
            {
                return Task.FromResult(_byId.Values.Count(u => u.Role == Role.Admin && u.CanSignIn(nowUtc)));
            }
            public void Add(User user) { _byId[_byId.Count + 1] = user; }
        }
    }
}
