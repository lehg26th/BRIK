using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Abstractions;
using BRIK.Application.Admin;
using BRIK.Application.Common;
using BRIK.Domain.Common;
using BRIK.Domain.Entities;
using BRIK.Domain.Enums;
using BRIK.Domain.Interfaces;
using BRIK.Tests.TestUtilities;
using Xunit;

namespace BRIK.Tests.Application.Admin
{
    public sealed class AdminUserServiceTests
    {
        private static readonly DateTime Now = DomainTestHelper.Now;

        // ---------- SetLockAsync ----------

        [Fact]
        public async Task SetLockAsync_WhenRegularUser_ReturnsForbiddenWithoutTouchingPersistence()
        {
            User target = CreateUser(2, "alice", Role.User);
            var users = new FakeUserRepository(target);
            var uow = new FakeUnitOfWork();
            var service = CreateService(RegularUser(2), users, uow);

            Result result = await service.SetLockAsync(2, true, CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.Forbidden, result.Error.Type);
            Assert.False(target.IsLocked);
            Assert.Equal(0, users.GetByIdCalls);
            Assert.Equal(0, uow.SaveCount);
        }

        [Fact]
        public async Task SetLockAsync_WhenGuest_ReturnsForbiddenWithoutTouchingPersistence()
        {
            User target = CreateUser(2, "alice", Role.User);
            var users = new FakeUserRepository(target);
            var uow = new FakeUnitOfWork();
            var service = CreateService(GuestUser(), users, uow);

            Result result = await service.SetLockAsync(2, false, CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.Forbidden, result.Error.Type);
            Assert.Equal(0, users.GetByIdCalls);
            Assert.Equal(0, users.CountActiveAdminsCalls);
            Assert.Equal(0, uow.SaveCount);
        }

        [Theory]
        [InlineData(null)]
        [InlineData(0)]
        [InlineData(-1)]
        public async Task SetLockAsync_WhenAdminHasMissingOrNonPositiveUserId_ReturnsForbiddenWithoutTouchingRepository(int? actorUserId)
        {
            User target = CreateUser(2, "alice", Role.User);
            var users = new FakeUserRepository(target);
            var uow = new FakeUnitOfWork();
            var actor = new StubCurrentUser(true, actorUserId, "admin", true);
            var service = CreateService(actor, users, uow);

            Result result = await service.SetLockAsync(2, true, CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.Forbidden, result.Error.Type);
            Assert.False(target.IsLocked);
            Assert.Equal(0, users.GetByIdCalls);
            Assert.Equal(0, users.CountActiveAdminsCalls);
            Assert.Equal(0, uow.SaveCount);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-5)]
        public async Task SetLockAsync_NonPositiveUserId_ReturnsUserNotFoundWithoutQueryingRepository(int invalidId)
        {
            var users = new FakeUserRepository(CreateUser(1, "admin", Role.Admin));
            var uow = new FakeUnitOfWork();
            var service = CreateService(AdminUser(1), users, uow);

            Result result = await service.SetLockAsync(invalidId, true, CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.NotFound, result.Error.Type);
            Assert.Equal(AdminUserErrorCodes.UserNotFound, result.Error.Code);
            Assert.Equal(0, users.GetByIdCalls);
            Assert.Equal(0, uow.SaveCount);
        }

        [Fact]
        public async Task SetLockAsync_MissingUser_ReturnsUserNotFoundWithoutSaving()
        {
            var users = new FakeUserRepository(CreateUser(1, "admin", Role.Admin));
            var uow = new FakeUnitOfWork();
            var service = CreateService(AdminUser(1), users, uow);

            Result result = await service.SetLockAsync(999, true, CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.NotFound, result.Error.Type);
            Assert.Equal(AdminUserErrorCodes.UserNotFound, result.Error.Code);
            Assert.Equal(1, users.GetByIdCalls);
            Assert.Equal(0, uow.SaveCount);
        }

        [Theory]
        [InlineData(true, "tự khóa")]
        [InlineData(false, "tự mở khóa")]
        public async Task SetLockAsync_SelfTarget_ReturnsCannotLockSelfWithDistinctMessageWithoutTouchingPersistence(
            bool lockAccount,
            string expectedMessagePart)
        {
            User self = CreateUser(1, "admin1", Role.Admin);
            User otherAdmin = CreateUser(2, "admin2", Role.Admin);
            var users = new FakeUserRepository(self, otherAdmin);
            var uow = new FakeUnitOfWork();
            var service = CreateService(AdminUser(1), users, uow);

            Result result = await service.SetLockAsync(1, lockAccount, CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.Validation, result.Error.Type);
            Assert.Equal(AdminUserErrorCodes.CannotLockSelf, result.Error.Code);
            Assert.Contains(expectedMessagePart, result.Error.Message);
            Assert.False(self.IsLocked);
            Assert.Equal(0, users.GetByIdCalls);
            Assert.Equal(0, users.CountActiveAdminsCalls);
            Assert.Equal(0, uow.SaveCount);
        }

        [Fact]
        public async Task SetLockAsync_LockRegularUser_SetsIsLockedAndSaves()
        {
            User admin = CreateUser(1, "admin", Role.Admin);
            User alice = CreateUser(2, "alice", Role.User);
            var users = new FakeUserRepository(admin, alice);
            var uow = new FakeUnitOfWork();
            var service = CreateService(AdminUser(1), users, uow);

            Result result = await service.SetLockAsync(2, true, CancellationToken.None);

            Assert.True(result.IsSuccess);
            Assert.True(alice.IsLocked);
            Assert.Equal(0, users.CountActiveAdminsCalls);
            Assert.Equal(1, uow.SaveCount);
        }

        [Fact]
        public async Task SetLockAsync_UnlockAdminLockedUser_ClearsLockAndSaves()
        {
            User admin = CreateUser(1, "admin", Role.Admin);
            User bob = CreateUser(2, "bob", Role.User);
            bob.Lock();
            var users = new FakeUserRepository(admin, bob);
            var uow = new FakeUnitOfWork();
            var service = CreateService(AdminUser(1), users, uow);

            Result result = await service.SetLockAsync(2, false, CancellationToken.None);

            Assert.True(result.IsSuccess);
            Assert.False(bob.IsLocked);
            Assert.True(bob.CanSignIn(Now));
            Assert.Equal(1, uow.SaveCount);
        }

        [Fact]
        public async Task SetLockAsync_UnlockTemporarilyLockedUser_ClearsLockedUntilAndFailedLoginCounter()
        {
            User admin = CreateUser(1, "admin", Role.Admin);
            User bob = CreateUser(2, "bob", Role.User);
            for (int i = 0; i < User.MaxFailedLoginAttempts; i++)
            {
                bob.RegisterFailedLogin(Now);
            }
            Assert.True(bob.IsTemporarilyLocked(Now));
            Assert.NotNull(bob.LockedUntil);

            var users = new FakeUserRepository(admin, bob);
            var uow = new FakeUnitOfWork();
            var service = CreateService(AdminUser(1), users, uow);

            Result result = await service.SetLockAsync(2, false, CancellationToken.None);

            Assert.True(result.IsSuccess);
            Assert.False(bob.IsLocked);
            Assert.Null(bob.LockedUntil);
            Assert.Equal(0, bob.FailedLoginCount);
            Assert.Null(bob.FailedLoginWindowStart);
            Assert.False(bob.IsTemporarilyLocked(Now));
            Assert.True(bob.CanSignIn(Now));
            Assert.Equal(1, uow.SaveCount);
        }

        [Fact]
        public async Task SetLockAsync_LockOtherActiveAdminWhenAtLeastTwoActiveAdmins_SucceedsAndSaves()
        {
            User admin1 = CreateUser(1, "admin1", Role.Admin);
            User admin2 = CreateUser(2, "admin2", Role.Admin);
            var users = new FakeUserRepository(admin1, admin2);
            var uow = new FakeUnitOfWork();
            var service = CreateService(AdminUser(1), users, uow);

            Result result = await service.SetLockAsync(2, true, CancellationToken.None);

            Assert.True(result.IsSuccess);
            Assert.True(admin2.IsLocked);
            Assert.Equal(1, users.CountActiveAdminsCalls);
            Assert.Equal(1, uow.SaveCount);
        }

        [Fact]
        public async Task SetLockAsync_LockLastActiveAdmin_ReturnsLastActiveAdminConflictWithoutSaving()
        {
            // Caller (id 1) is already locked in DB while target (id 2) is the sole active admin;
            // locked admin (id 3) and regular user (id 4) must not count as active admins.
            User callerLocked = CreateUser(1, "admin1", Role.Admin, isLocked: true);
            User soleActiveAdmin = CreateUser(2, "admin2", Role.Admin);
            User anotherLockedAdmin = CreateUser(3, "admin3", Role.Admin, isLocked: true);
            User regular = CreateUser(4, "alice", Role.User);
            var users = new FakeUserRepository(callerLocked, soleActiveAdmin, anotherLockedAdmin, regular);
            var uow = new FakeUnitOfWork();
            var service = CreateService(AdminUser(1), users, uow);

            Result result = await service.SetLockAsync(2, true, CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.Conflict, result.Error.Type);
            Assert.Equal(AdminUserErrorCodes.LastActiveAdmin, result.Error.Code);
            Assert.False(soleActiveAdmin.IsLocked);
            Assert.Equal(1, users.CountActiveAdminsCalls);
            Assert.Equal(0, uow.SaveCount);
        }

        [Fact]
        public async Task SetLockAsync_UnlockOtherLockedAdmin_SucceedsWithoutCountingActiveAdmins()
        {
            User admin1 = CreateUser(1, "admin1", Role.Admin);
            User lockedAdmin = CreateUser(2, "admin2", Role.Admin, isLocked: true);
            var users = new FakeUserRepository(admin1, lockedAdmin);
            var uow = new FakeUnitOfWork();
            var service = CreateService(AdminUser(1), users, uow);

            Result result = await service.SetLockAsync(2, false, CancellationToken.None);

            Assert.True(result.IsSuccess);
            Assert.False(lockedAdmin.IsLocked);
            Assert.Equal(0, users.CountActiveAdminsCalls);
            Assert.Equal(1, uow.SaveCount);
        }

        [Fact]
        public async Task SetLockAsync_LockAlreadyLockedAdmin_SucceedsWithoutLastActiveAdminBlock()
        {
            User admin1 = CreateUser(1, "admin1", Role.Admin);
            User lockedAdmin = CreateUser(2, "admin2", Role.Admin, isLocked: true);
            var users = new FakeUserRepository(admin1, lockedAdmin);
            var uow = new FakeUnitOfWork();
            var service = CreateService(AdminUser(1), users, uow);

            Result result = await service.SetLockAsync(2, true, CancellationToken.None);

            Assert.True(result.IsSuccess);
            Assert.True(lockedAdmin.IsLocked);
            Assert.Equal(0, users.CountActiveAdminsCalls);
            Assert.Equal(1, uow.SaveCount);
        }

        // ---------- ChangeRoleAsync ----------

        [Fact]
        public async Task ChangeRoleAsync_WhenRegularUser_ReturnsForbiddenWithoutTouchingPersistence()
        {
            User target = CreateUser(2, "alice", Role.User);
            var users = new FakeUserRepository(target);
            var uow = new FakeUnitOfWork();
            var service = CreateService(RegularUser(2), users, uow);

            Result result = await service.ChangeRoleAsync(2, Role.Admin, CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.Forbidden, result.Error.Type);
            Assert.Equal(Role.User, target.Role);
            Assert.Equal(0, users.GetByIdCalls);
            Assert.Equal(0, uow.SaveCount);
        }

        [Fact]
        public async Task ChangeRoleAsync_WhenGuest_ReturnsForbiddenWithoutTouchingPersistence()
        {
            var users = new FakeUserRepository(CreateUser(2, "alice", Role.User));
            var uow = new FakeUnitOfWork();
            var service = CreateService(GuestUser(), users, uow);

            Result result = await service.ChangeRoleAsync(2, Role.Admin, CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.Forbidden, result.Error.Type);
            Assert.Equal(0, users.GetByIdCalls);
            Assert.Equal(0, users.CountActiveAdminsCalls);
            Assert.Equal(0, uow.SaveCount);
        }

        [Theory]
        [InlineData(null)]
        [InlineData(0)]
        [InlineData(-1)]
        public async Task ChangeRoleAsync_WhenAdminHasMissingOrNonPositiveUserId_ReturnsForbiddenWithoutTouchingRepository(int? actorUserId)
        {
            User target = CreateUser(2, "alice", Role.User);
            var users = new FakeUserRepository(target);
            var uow = new FakeUnitOfWork();
            var actor = new StubCurrentUser(true, actorUserId, "admin", true);
            var service = CreateService(actor, users, uow);

            Result result = await service.ChangeRoleAsync(2, Role.Admin, CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.Forbidden, result.Error.Type);
            Assert.Equal(Role.User, target.Role);
            Assert.Equal(0, users.GetByIdCalls);
            Assert.Equal(0, users.CountActiveAdminsCalls);
            Assert.Equal(0, uow.SaveCount);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-3)]
        public async Task ChangeRoleAsync_NonPositiveUserId_ReturnsUserNotFoundWithoutQueryingRepository(int invalidId)
        {
            var users = new FakeUserRepository(CreateUser(1, "admin", Role.Admin));
            var uow = new FakeUnitOfWork();
            var service = CreateService(AdminUser(1), users, uow);

            Result result = await service.ChangeRoleAsync(invalidId, Role.User, CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.NotFound, result.Error.Type);
            Assert.Equal(AdminUserErrorCodes.UserNotFound, result.Error.Code);
            Assert.Equal(0, users.GetByIdCalls);
            Assert.Equal(0, uow.SaveCount);
        }

        [Fact]
        public async Task ChangeRoleAsync_MissingUser_ReturnsUserNotFoundWithoutSaving()
        {
            var users = new FakeUserRepository(CreateUser(1, "admin", Role.Admin));
            var uow = new FakeUnitOfWork();
            var service = CreateService(AdminUser(1), users, uow);

            Result result = await service.ChangeRoleAsync(999, Role.Admin, CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.NotFound, result.Error.Type);
            Assert.Equal(AdminUserErrorCodes.UserNotFound, result.Error.Code);
            Assert.Equal(1, users.GetByIdCalls);
            Assert.Equal(0, uow.SaveCount);
        }

        [Theory]
        [InlineData(Role.User)]
        [InlineData(Role.Admin)]
        public async Task ChangeRoleAsync_SelfTargetSameOrLowerRole_ReturnsCannotChangeOwnRoleWithoutSaving(Role targetRole)
        {
            User self = CreateUser(1, "admin1", Role.Admin);
            User otherAdmin = CreateUser(2, "admin2", Role.Admin);
            var users = new FakeUserRepository(self, otherAdmin);
            var uow = new FakeUnitOfWork();
            var service = CreateService(AdminUser(1), users, uow);

            Result result = await service.ChangeRoleAsync(1, targetRole, CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.Validation, result.Error.Type);
            Assert.Equal(AdminUserErrorCodes.CannotChangeOwnRole, result.Error.Code);
            Assert.Equal(Role.Admin, self.Role);
            Assert.Equal(0, users.CountActiveAdminsCalls);
            Assert.Equal(0, uow.SaveCount);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(999)]
        public async Task ChangeRoleAsync_UndefinedRoleOnOtherUser_ReturnsInvalidValueWithoutQueryingRepository(int rawRole)
        {
            User admin = CreateUser(1, "admin", Role.Admin);
            User alice = CreateUser(2, "alice", Role.User);
            var users = new FakeUserRepository(admin, alice);
            var uow = new FakeUnitOfWork();
            var service = CreateService(AdminUser(1), users, uow);

            Result result = await service.ChangeRoleAsync(2, (Role)rawRole, CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.Validation, result.Error.Type);
            Assert.Equal(DomainErrorCodes.InvalidValue, result.Error.Code);
            Assert.Equal(Role.User, alice.Role);
            Assert.Equal(0, users.GetByIdCalls);
            Assert.Equal(0, users.CountActiveAdminsCalls);
            Assert.Equal(0, uow.SaveCount);
        }

        [Fact]
        public async Task ChangeRoleAsync_PromoteUserToAdmin_UpdatesRoleAndSaves()
        {
            User admin = CreateUser(1, "admin", Role.Admin);
            User alice = CreateUser(2, "alice", Role.User);
            var users = new FakeUserRepository(admin, alice);
            var uow = new FakeUnitOfWork();
            var service = CreateService(AdminUser(1), users, uow);

            Result result = await service.ChangeRoleAsync(2, Role.Admin, CancellationToken.None);

            Assert.True(result.IsSuccess);
            Assert.Equal(Role.Admin, alice.Role);
            Assert.True(alice.IsAdmin);
            Assert.Equal(0, users.CountActiveAdminsCalls);
            Assert.Equal(1, uow.SaveCount);
        }

        [Fact]
        public async Task ChangeRoleAsync_DemoteOtherActiveAdminWhenAtLeastTwoActiveAdmins_SucceedsAndSaves()
        {
            User admin1 = CreateUser(1, "admin1", Role.Admin);
            User admin2 = CreateUser(2, "admin2", Role.Admin);
            var users = new FakeUserRepository(admin1, admin2);
            var uow = new FakeUnitOfWork();
            var service = CreateService(AdminUser(1), users, uow);

            Result result = await service.ChangeRoleAsync(2, Role.User, CancellationToken.None);

            Assert.True(result.IsSuccess);
            Assert.Equal(Role.User, admin2.Role);
            Assert.False(admin2.IsAdmin);
            Assert.Equal(1, users.CountActiveAdminsCalls);
            Assert.Equal(1, uow.SaveCount);
        }

        [Fact]
        public async Task ChangeRoleAsync_DemoteLastActiveAdmin_ReturnsLastActiveAdminConflictWithoutSaving()
        {
            User callerLocked = CreateUser(1, "admin1", Role.Admin, isLocked: true);
            User soleActiveAdmin = CreateUser(2, "admin2", Role.Admin);
            User anotherLockedAdmin = CreateUser(3, "admin3", Role.Admin, isLocked: true);
            User regular = CreateUser(4, "alice", Role.User);
            var users = new FakeUserRepository(callerLocked, soleActiveAdmin, anotherLockedAdmin, regular);
            var uow = new FakeUnitOfWork();
            var service = CreateService(AdminUser(1), users, uow);

            Result result = await service.ChangeRoleAsync(2, Role.User, CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.Conflict, result.Error.Type);
            Assert.Equal(AdminUserErrorCodes.LastActiveAdmin, result.Error.Code);
            Assert.Equal(Role.Admin, soleActiveAdmin.Role);
            Assert.Equal(1, users.CountActiveAdminsCalls);
            Assert.Equal(0, uow.SaveCount);
        }

        [Fact]
        public async Task ChangeRoleAsync_DemoteLockedAdminWhenOnlyOneActiveAdmin_SucceedsWithoutBlocking()
        {
            User soleActiveAdmin = CreateUser(1, "admin1", Role.Admin);
            User lockedAdmin = CreateUser(2, "admin2", Role.Admin, isLocked: true);
            var users = new FakeUserRepository(soleActiveAdmin, lockedAdmin);
            var uow = new FakeUnitOfWork();
            var service = CreateService(AdminUser(1), users, uow);

            Result result = await service.ChangeRoleAsync(2, Role.User, CancellationToken.None);

            Assert.True(result.IsSuccess);
            Assert.Equal(Role.User, lockedAdmin.Role);
            Assert.Equal(0, users.CountActiveAdminsCalls);
            Assert.Equal(1, uow.SaveCount);
        }

        [Fact]
        public async Task ChangeRoleAsync_KeepOtherActiveAdminAsAdmin_SucceedsWithoutCheckingActiveAdminCount()
        {
            User callerLocked = CreateUser(1, "admin1", Role.Admin, isLocked: true);
            User soleActiveAdmin = CreateUser(2, "admin2", Role.Admin);
            var users = new FakeUserRepository(callerLocked, soleActiveAdmin);
            var uow = new FakeUnitOfWork();
            var service = CreateService(AdminUser(1), users, uow);

            Result result = await service.ChangeRoleAsync(2, Role.Admin, CancellationToken.None);

            Assert.True(result.IsSuccess);
            Assert.Equal(Role.Admin, soleActiveAdmin.Role);
            Assert.Equal(0, users.CountActiveAdminsCalls);
            Assert.Equal(1, uow.SaveCount);
        }

        // ---------- TemporaryLockAsync ----------

        [Fact]
        public async Task TemporaryLockAsync_WhenRegularUser_ReturnsForbiddenWithoutTouchingPersistence()
        {
            User target = CreateUser(2, "alice", Role.User);
            var users = new FakeUserRepository(target);
            var uow = new FakeUnitOfWork();
            var service = CreateService(RegularUser(2), users, uow);

            Result result = await service.TemporaryLockAsync(2, 60, CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.Forbidden, result.Error.Type);
            Assert.Null(target.LockedUntil);
            Assert.Equal(0, users.GetByIdCalls);
            Assert.Equal(0, users.CountActiveAdminsCalls);
            Assert.Equal(0, uow.SaveCount);
        }

        [Fact]
        public async Task TemporaryLockAsync_WhenGuest_ReturnsForbiddenWithoutTouchingPersistence()
        {
            var users = new FakeUserRepository(CreateUser(2, "alice", Role.User));
            var uow = new FakeUnitOfWork();
            var service = CreateService(GuestUser(), users, uow);

            Result result = await service.TemporaryLockAsync(2, 60, CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.Forbidden, result.Error.Type);
            Assert.Equal(0, users.GetByIdCalls);
            Assert.Equal(0, users.CountActiveAdminsCalls);
            Assert.Equal(0, uow.SaveCount);
        }

        [Theory]
        [InlineData(null)]
        [InlineData(0)]
        [InlineData(-1)]
        public async Task TemporaryLockAsync_WhenAdminHasMissingOrNonPositiveUserId_ReturnsForbiddenWithoutTouchingRepository(int? actorUserId)
        {
            User target = CreateUser(2, "alice", Role.User);
            var users = new FakeUserRepository(target);
            var uow = new FakeUnitOfWork();
            var actor = new StubCurrentUser(true, actorUserId, "admin", true);
            var service = CreateService(actor, users, uow);

            Result result = await service.TemporaryLockAsync(2, 60, CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.Forbidden, result.Error.Type);
            Assert.Null(target.LockedUntil);
            Assert.Equal(0, users.GetByIdCalls);
            Assert.Equal(0, users.CountActiveAdminsCalls);
            Assert.Equal(0, uow.SaveCount);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-5)]
        public async Task TemporaryLockAsync_NonPositiveUserId_ReturnsUserNotFoundWithoutQueryingRepository(int invalidId)
        {
            var users = new FakeUserRepository(CreateUser(1, "admin", Role.Admin));
            var uow = new FakeUnitOfWork();
            var service = CreateService(AdminUser(1), users, uow);

            Result result = await service.TemporaryLockAsync(invalidId, 60, CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.NotFound, result.Error.Type);
            Assert.Equal(AdminUserErrorCodes.UserNotFound, result.Error.Code);
            Assert.Equal(0, users.GetByIdCalls);
            Assert.Equal(0, uow.SaveCount);
        }

        [Fact]
        public async Task TemporaryLockAsync_SelfTarget_ReturnsCannotLockSelfWithoutTouchingPersistence()
        {
            User self = CreateUser(1, "admin1", Role.Admin);
            User otherAdmin = CreateUser(2, "admin2", Role.Admin);
            var users = new FakeUserRepository(self, otherAdmin);
            var uow = new FakeUnitOfWork();
            var service = CreateService(AdminUser(1), users, uow);

            Result result = await service.TemporaryLockAsync(1, 60, CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.Validation, result.Error.Type);
            Assert.Equal(AdminUserErrorCodes.CannotLockSelf, result.Error.Code);
            Assert.Contains("tự tạm khóa", result.Error.Message);
            Assert.Null(self.LockedUntil);
            Assert.Equal(0, users.GetByIdCalls);
            Assert.Equal(0, users.CountActiveAdminsCalls);
            Assert.Equal(0, uow.SaveCount);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        [InlineData(-60)]
        [InlineData(AdminUserService.MaxTemporaryLockMinutes + 1)]
        public async Task TemporaryLockAsync_InvalidDuration_ReturnsInvalidLockDurationWithoutQueryingRepository(int durationMinutes)
        {
            User admin = CreateUser(1, "admin", Role.Admin);
            User alice = CreateUser(2, "alice", Role.User);
            var users = new FakeUserRepository(admin, alice);
            var uow = new FakeUnitOfWork();
            var service = CreateService(AdminUser(1), users, uow);

            Result result = await service.TemporaryLockAsync(2, durationMinutes, CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.Validation, result.Error.Type);
            Assert.Equal(AdminUserErrorCodes.InvalidLockDuration, result.Error.Code);
            Assert.Null(alice.LockedUntil);
            Assert.Equal(0, users.GetByIdCalls);
            Assert.Equal(0, users.CountActiveAdminsCalls);
            Assert.Equal(0, uow.SaveCount);
        }

        [Fact]
        public async Task TemporaryLockAsync_MissingUser_ReturnsUserNotFoundWithoutSaving()
        {
            var users = new FakeUserRepository(CreateUser(1, "admin", Role.Admin));
            var uow = new FakeUnitOfWork();
            var service = CreateService(AdminUser(1), users, uow);

            Result result = await service.TemporaryLockAsync(999, 60, CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.NotFound, result.Error.Type);
            Assert.Equal(AdminUserErrorCodes.UserNotFound, result.Error.Code);
            Assert.Equal(1, users.GetByIdCalls);
            Assert.Equal(0, uow.SaveCount);
        }

        [Theory]
        [InlineData(1)]
        [InlineData(45)]
        [InlineData(AdminUserService.MaxTemporaryLockMinutes)]
        public async Task TemporaryLockAsync_ValidDurationBoundariesOnRegularUser_SetsLockedUntilKeepsIsLockedFalseAndSaves(int durationMinutes)
        {
            User admin = CreateUser(1, "admin", Role.Admin);
            User alice = CreateUser(2, "alice", Role.User);
            var users = new FakeUserRepository(admin, alice);
            var uow = new FakeUnitOfWork();
            var clock = new MutableClock(Now);
            var service = CreateService(AdminUser(1), users, uow, clock);

            Result result = await service.TemporaryLockAsync(2, durationMinutes, CancellationToken.None);

            Assert.True(result.IsSuccess);
            Assert.Equal(Now.AddMinutes(durationMinutes), alice.LockedUntil);
            Assert.False(alice.IsLocked);
            Assert.True(alice.IsTemporarilyLocked(Now));
            Assert.Equal(0, users.CountActiveAdminsCalls);
            Assert.Equal(1, uow.SaveCount);
        }

        [Fact]
        public async Task TemporaryLockAsync_OtherActiveAdminWhenAtLeastTwoActiveAdmins_SucceedsAndSetsLockedUntil()
        {
            User admin1 = CreateUser(1, "admin1", Role.Admin);
            User admin2 = CreateUser(2, "admin2", Role.Admin);
            var users = new FakeUserRepository(admin1, admin2);
            var uow = new FakeUnitOfWork();
            var clock = new MutableClock(Now);
            var service = CreateService(AdminUser(1), users, uow, clock);

            Result result = await service.TemporaryLockAsync(2, 120, CancellationToken.None);

            Assert.True(result.IsSuccess);
            Assert.Equal(Now.AddMinutes(120), admin2.LockedUntil);
            Assert.False(admin2.IsLocked);
            Assert.Equal(1, users.CountActiveAdminsCalls);
            Assert.Equal(1, uow.SaveCount);
        }

        [Fact]
        public async Task TemporaryLockAsync_LastActiveAdmin_ReturnsLastActiveAdminConflictWithoutSaving()
        {
            User callerLocked = CreateUser(1, "admin1", Role.Admin, isLocked: true);
            User soleActiveAdmin = CreateUser(2, "admin2", Role.Admin);
            var users = new FakeUserRepository(callerLocked, soleActiveAdmin);
            var uow = new FakeUnitOfWork();
            var clock = new MutableClock(Now);
            var service = CreateService(AdminUser(1), users, uow, clock);

            Result result = await service.TemporaryLockAsync(2, 60, CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.Conflict, result.Error.Type);
            Assert.Equal(AdminUserErrorCodes.LastActiveAdmin, result.Error.Code);
            Assert.Null(soleActiveAdmin.LockedUntil);
            Assert.Equal(1, users.CountActiveAdminsCalls);
            Assert.Equal(0, uow.SaveCount);
        }

        [Fact]
        public async Task TemporaryLockAsync_AlreadyTemporarilyLockedAdmin_UpdatesLockedUntilWithoutLastActiveAdminBlock()
        {
            User soleActiveAdmin = CreateUser(1, "admin1", Role.Admin);
            User tempLockedAdmin = CreateUser(2, "admin2", Role.Admin);
            tempLockedAdmin.TemporaryLock(Now.AddMinutes(10), Now);
            var users = new FakeUserRepository(soleActiveAdmin, tempLockedAdmin);
            var uow = new FakeUnitOfWork();
            var clock = new MutableClock(Now);
            var service = CreateService(AdminUser(1), users, uow, clock);

            Result result = await service.TemporaryLockAsync(2, 60, CancellationToken.None);

            Assert.True(result.IsSuccess);
            Assert.Equal(Now.AddMinutes(60), tempLockedAdmin.LockedUntil);
            Assert.Equal(0, users.CountActiveAdminsCalls);
            Assert.Equal(1, uow.SaveCount);
        }

        // ---------- Interaction between temporary lock on Admin B and LastActiveAdmin guard on Admin A ----------

        [Fact]
        public async Task LastActiveAdmin_WhenSecondAdminHasActiveTemporaryLock_BlocksLockTempLockAndDemoteOfRemainingAdmin()
        {
            User callerLocked = CreateUser(1, "admin_caller", Role.Admin, isLocked: true);
            User adminB = CreateUser(2, "adminB", Role.Admin);
            adminB.TemporaryLock(Now.AddMinutes(30), Now);
            User adminA = CreateUser(3, "adminA", Role.Admin);
            var users = new FakeUserRepository(callerLocked, adminB, adminA);
            var uow = new FakeUnitOfWork();
            var clock = new MutableClock(Now.AddMinutes(15));
            var service = CreateService(AdminUser(1), users, uow, clock);

            Result lockResult = await service.SetLockAsync(3, true, CancellationToken.None);
            Result tempLockResult = await service.TemporaryLockAsync(3, 60, CancellationToken.None);
            Result demoteResult = await service.ChangeRoleAsync(3, Role.User, CancellationToken.None);

            Assert.Equal(AdminUserErrorCodes.LastActiveAdmin, lockResult.Error.Code);
            Assert.Equal(AdminUserErrorCodes.LastActiveAdmin, tempLockResult.Error.Code);
            Assert.Equal(AdminUserErrorCodes.LastActiveAdmin, demoteResult.Error.Code);
            Assert.False(adminA.IsLocked);
            Assert.Null(adminA.LockedUntil);
            Assert.Equal(Role.Admin, adminA.Role);
            Assert.Equal(0, uow.SaveCount);
        }

        [Fact]
        public async Task LastActiveAdmin_WhenSecondAdminTemporaryLockExpired_AllowsLockAndDemoteOfOtherAdmin()
        {
            User callerLocked = CreateUser(1, "admin_caller", Role.Admin, isLocked: true);
            User adminB = CreateUser(2, "adminB", Role.Admin);
            adminB.TemporaryLock(Now.AddMinutes(30), Now);
            User adminA = CreateUser(3, "adminA", Role.Admin);
            var users = new FakeUserRepository(callerLocked, adminB, adminA);
            var uow = new FakeUnitOfWork();
            // Exact boundary: LockedUntil <= now means Admin B is active again.
            var clock = new MutableClock(Now.AddMinutes(30));
            var service = CreateService(AdminUser(1), users, uow, clock);

            Result lockResult = await service.SetLockAsync(3, true, CancellationToken.None);
            Assert.True(lockResult.IsSuccess);
            Assert.True(adminA.IsLocked);

            // Reset Admin A to active so we can also verify ChangeRoleAsync works when Admin B's temporary lock expired.
            Result unlockResult = await service.SetLockAsync(3, false, CancellationToken.None);
            Assert.True(unlockResult.IsSuccess);

            Result demoteResult = await service.ChangeRoleAsync(3, Role.User, CancellationToken.None);
            Assert.True(demoteResult.IsSuccess);
            Assert.Equal(Role.User, adminA.Role);
            Assert.Equal(3, uow.SaveCount);
        }

        [Fact]
        public async Task LastActiveAdmin_WhenSecondAdminTemporaryLockExpired_AllowsTemporaryLockOfOtherAdmin()
        {
            User callerLocked = CreateUser(1, "admin_caller", Role.Admin, isLocked: true);
            User adminB = CreateUser(2, "adminB", Role.Admin);
            adminB.TemporaryLock(Now.AddMinutes(30), Now);
            User adminA = CreateUser(3, "adminA", Role.Admin);
            var users = new FakeUserRepository(callerLocked, adminB, adminA);
            var uow = new FakeUnitOfWork();
            var clock = new MutableClock(Now.AddMinutes(31));
            var service = CreateService(AdminUser(1), users, uow, clock);

            Result tempLockResult = await service.TemporaryLockAsync(3, 60, CancellationToken.None);

            Assert.True(tempLockResult.IsSuccess);
            Assert.Equal(clock.UtcNow.AddMinutes(60), adminA.LockedUntil);
            Assert.Equal(1, uow.SaveCount);
        }

        private static AdminUserService CreateService(
            ICurrentUser currentUser,
            FakeUserRepository users,
            FakeUnitOfWork uow,
            IClock clock = null)
        {
            return new AdminUserService(currentUser, users, uow, clock ?? new MutableClock(Now));
        }

        private static User CreateUser(int id, string userName, Role role, bool isLocked = false)
        {
            User user = User.Register(userName, userName + "@example.com", "HASH:secret", Now).WithId(id);
            user.ChangeRole(role);
            if (isLocked)
            {
                user.Lock();
            }
            return user;
        }

        private static ICurrentUser AdminUser(int id) { return new StubCurrentUser(true, id, "admin", true); }
        private static ICurrentUser RegularUser(int id) { return new StubCurrentUser(true, id, "alice", false); }
        private static ICurrentUser GuestUser() { return new StubCurrentUser(false, null, null, false); }

        private sealed class FakeUserRepository : IUserRepository
        {
            private readonly Dictionary<int, User> _users;

            public FakeUserRepository(params User[] seed)
            {
                _users = seed.ToDictionary(u => u.Id);
            }

            public int GetByIdCalls { get; private set; }
            public int CountActiveAdminsCalls { get; private set; }

            public Task<User> GetByIdAsync(int id, CancellationToken cancellationToken)
            {
                GetByIdCalls++;
                User user;
                return Task.FromResult(_users.TryGetValue(id, out user) ? user : null);
            }

            public Task<int> CountActiveAdminsAsync(DateTime nowUtc, CancellationToken cancellationToken)
            {
                CountActiveAdminsCalls++;
                return Task.FromResult(_users.Values.Count(u => u.Role == Role.Admin && u.CanSignIn(nowUtc)));
            }

            public Task<User> GetByUserNameAsync(string userName, CancellationToken cancellationToken) { throw new NotImplementedException(); }
            public Task<bool> ExistsByUserNameAsync(string userName, CancellationToken cancellationToken) { throw new NotImplementedException(); }
            public Task<bool> ExistsByEmailAsync(string email, CancellationToken cancellationToken) { throw new NotImplementedException(); }
            public void Add(User user) { throw new NotImplementedException(); }
        }

        private sealed class FakeUnitOfWork : IUnitOfWork
        {
            public int SaveCount { get; private set; }

            public Task<int> SaveChangesAsync(CancellationToken cancellationToken)
            {
                SaveCount++;
                return Task.FromResult(1);
            }
        }

        private sealed class MutableClock : IClock
        {
            public MutableClock(DateTime utcNow) { UtcNow = utcNow; }
            public DateTime UtcNow { get; set; }
        }

        private sealed class StubCurrentUser : ICurrentUser
        {
            public StubCurrentUser(bool authenticated, int? userId, string userName, bool isAdmin)
            {
                IsAuthenticated = authenticated;
                UserId = userId;
                UserName = userName;
                IsAdmin = isAdmin;
            }

            public bool IsAuthenticated { get; private set; }
            public int? UserId { get; private set; }
            public string UserName { get; private set; }
            public bool IsAdmin { get; private set; }
        }
    }
}
