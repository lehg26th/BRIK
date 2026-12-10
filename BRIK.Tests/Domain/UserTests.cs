using System;
using BRIK.Domain.Common;
using BRIK.Domain.Entities;
using BRIK.Domain.Enums;
using BRIK.Tests.TestUtilities;
using Xunit;

namespace BRIK.Tests.Domain
{
    public class UserTests
    {
        private static readonly DateTime T0 = DomainTestHelper.Now;

        private static User NewUser()
        {
            return User.Register("alice", "alice@example.com", "hash", T0);
        }

        private static void Fail(User u, DateTime at, int times)
        {
            for (var i = 0; i < times; i++) u.RegisterFailedLogin(at);
        }

        [Fact]
        public void Register_Valid_IsRoleUserNotLockedWithCreatedAt()
        {
            var u = NewUser();
            Assert.Equal(Role.User, u.Role);
            Assert.False(u.IsAdmin);
            Assert.False(u.IsLocked);
            Assert.Equal(T0, u.CreatedAt);
            Assert.Equal("hash", u.PasswordHash);
            Assert.Equal(0, u.FailedLoginCount);
        }

        [Fact]
        public void Register_Email_IsTrimmedAndLowercased()
        {
            var u = User.Register("alice", "  Alice@Example.COM ", "hash", T0);
            Assert.Equal("alice@example.com", u.Email);
        }

        [Fact]
        public void Register_UserName_IsTrimmed()
        {
            Assert.Equal("alice", User.Register("  alice ", "a@b.c", "h", T0).UserName);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void Register_BlankUserName_ThrowsRequired(string name)
        {
            DomainTestHelper.AssertCode(DomainErrorCodes.Required, () => User.Register(name, "a@b.c", "h", T0));
        }

        [Fact]
        public void Register_UserName50_OkAnd51_TooLong()
        {
            Assert.Equal(50, User.Register(new string('u', 50), "a@b.c", "h", T0).UserName.Length);
            DomainTestHelper.AssertCode(DomainErrorCodes.TooLong,
                () => User.Register(new string('u', 51), "a@b.c", "h", T0));
        }

        [Theory]
        [InlineData("noatsign")]
        [InlineData("@b.c")]
        [InlineData("a@")]
        [InlineData("a@@b.c")]
        [InlineData("a@b@c")]
        [InlineData("a b@c.d")]
        public void Register_MalformedEmail_ThrowsEmailInvalid(string email)
        {
            DomainTestHelper.AssertCode(DomainErrorCodes.EmailInvalid, () => User.Register("alice", email, "h", T0));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("  ")]
        public void Register_BlankEmail_ThrowsRequired(string email)
        {
            DomainTestHelper.AssertCode(DomainErrorCodes.Required, () => User.Register("alice", email, "h", T0));
        }

        [Fact]
        public void Register_EmailLongerThan256_ThrowsTooLong()
        {
            var email = new string('a', 250) + "@b.com"; // 256
            Assert.Equal(256, email.Length);
            Assert.NotNull(User.Register("alice", email, "h", T0));
            DomainTestHelper.AssertCode(DomainErrorCodes.TooLong, () => User.Register("alice", "x" + email, "h", T0));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("  ")]
        public void Register_BlankPasswordHash_ThrowsRequired(string hash)
        {
            DomainTestHelper.AssertCode(DomainErrorCodes.Required, () => User.Register("alice", "a@b.c", hash, T0));
        }

        [Fact]
        public void Register_PasswordHash512Ok513TooLong()
        {
            Assert.NotNull(User.Register("alice", "a@b.c", new string('h', 512), T0));
            DomainTestHelper.AssertCode(DomainErrorCodes.TooLong,
                () => User.Register("alice", "a@b.c", new string('h', 513), T0));
        }

        [Fact]
        public void ChangePassword_Valid_ReplacesHash()
        {
            var u = NewUser();
            u.ChangePassword("new");
            Assert.Equal("new", u.PasswordHash);
        }

        [Fact]
        public void ChangePassword_Blank_ThrowsRequired()
        {
            DomainTestHelper.AssertCode(DomainErrorCodes.Required, () => NewUser().ChangePassword(" "));
        }

        [Fact]
        public void RegisterFailedLogin_FourFailures_NotLocked()
        {
            var u = NewUser();
            Fail(u, T0, 4);
            Assert.Equal(4, u.FailedLoginCount);
            Assert.False(u.IsTemporarilyLocked(T0));
            Assert.True(u.CanSignIn(T0));
            Assert.Null(u.LockedUntil);
        }

        [Fact]
        public void RegisterFailedLogin_FifthFailure_LocksUntilNowPlus15Minutes()
        {
            var u = NewUser();
            Fail(u, T0, 5);
            Assert.Equal(T0.AddMinutes(15), u.LockedUntil);
            Assert.True(u.IsTemporarilyLocked(T0));
            Assert.False(u.CanSignIn(T0));
            Assert.Equal(0, u.FailedLoginCount);
        }

        [Fact]
        public void RegisterFailedLogin_FifthFailureWithinWindow_UsesTimeOfFifthAttempt()
        {
            var u = NewUser();
            Fail(u, T0, 4);
            u.RegisterFailedLogin(T0.AddMinutes(14).AddSeconds(59));
            Assert.Equal(T0.AddMinutes(14).AddSeconds(59).AddMinutes(15), u.LockedUntil);
        }

        [Fact]
        public void RegisterFailedLogin_FifthFailureExactlyAtWindowEnd_WindowResetsSoNotLocked()
        {
            var u = NewUser();
            Fail(u, T0, 4);
            u.RegisterFailedLogin(T0.AddMinutes(15));
            Assert.Null(u.LockedUntil);
            Assert.Equal(1, u.FailedLoginCount);
            Assert.Equal(T0.AddMinutes(15), u.FailedLoginWindowStart);
        }

        [Fact]
        public void RegisterFailedLogin_AfterWindowExpires_CountRestarts()
        {
            var u = NewUser();
            Fail(u, T0, 4);
            var later = T0.AddMinutes(16);
            Fail(u, later, 4);
            Assert.Equal(4, u.FailedLoginCount);
            Assert.False(u.IsTemporarilyLocked(later));
        }

        [Fact]
        public void RegisterFailedLogin_WhileLocked_DoesNotExtendLock()
        {
            var u = NewUser();
            Fail(u, T0, 5);
            var lockedUntil = u.LockedUntil;
            Fail(u, T0.AddMinutes(5), 10);
            Assert.Equal(lockedUntil, u.LockedUntil);
            Assert.Equal(0, u.FailedLoginCount);
        }

        [Fact]
        public void CanSignIn_OneSecondBeforeLockedUntil_IsFalse()
        {
            var u = NewUser();
            Fail(u, T0, 5);
            Assert.False(u.CanSignIn(u.LockedUntil.Value.AddSeconds(-1)));
        }

        [Fact]
        public void CanSignIn_ExactlyAtLockedUntil_IsTrue()
        {
            var u = NewUser();
            Fail(u, T0, 5);
            Assert.True(u.CanSignIn(u.LockedUntil.Value));
            Assert.False(u.IsTemporarilyLocked(u.LockedUntil.Value));
        }

        [Fact]
        public void RegisterFailedLogin_AfterLockExpired_StartsFreshWindow()
        {
            var u = NewUser();
            Fail(u, T0, 5);
            var after = u.LockedUntil.Value;
            u.RegisterFailedLogin(after);
            Assert.Equal(1, u.FailedLoginCount);
            Assert.Equal(after, u.FailedLoginWindowStart);
        }

        [Fact]
        public void RegisterSuccessfulLogin_ResetsCounter()
        {
            var u = NewUser();
            Fail(u, T0, 4);
            u.RegisterSuccessfulLogin();
            Assert.Equal(0, u.FailedLoginCount);
            Assert.Null(u.FailedLoginWindowStart);
            Fail(u, T0, 4);
            Assert.False(u.IsTemporarilyLocked(T0));
        }

        [Fact]
        public void Lock_SetsLockedAndBlocksSignIn()
        {
            var u = NewUser();
            u.Lock();
            Assert.True(u.IsLocked);
            Assert.False(u.CanSignIn(T0));
            Assert.False(u.CanSignIn(T0.AddYears(10)));
        }

        [Fact]
        public void TemporaryLock_FutureTimestamp_SetsLockedUntilAndKeepsIsLockedFalse()
        {
            var u = NewUser();
            DateTime until = T0.AddMinutes(30);

            u.TemporaryLock(until, T0);

            Assert.Equal(until, u.LockedUntil);
            Assert.False(u.IsLocked);
            Assert.True(u.IsTemporarilyLocked(T0));
            Assert.False(u.CanSignIn(T0));
            Assert.False(u.IsTemporarilyLocked(until));
            Assert.True(u.CanSignIn(until));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        [InlineData(-3600)]
        public void TemporaryLock_AtOrBeforeNow_ThrowsInvalidValueWithoutChangingLockedUntil(int offsetSeconds)
        {
            var u = NewUser();
            DateTime invalidUntil = T0.AddSeconds(offsetSeconds);

            DomainTestHelper.AssertCode(DomainErrorCodes.InvalidValue, () => u.TemporaryLock(invalidUntil, T0));

            Assert.Null(u.LockedUntil);
            Assert.False(u.IsLocked);
        }

        [Fact]
        public void Unlock_ClearsAdminLockAndTemporaryLock()
        {
            var u = NewUser();
            Fail(u, T0, 5);
            u.Lock();
            u.Unlock();
            Assert.False(u.IsLocked);
            Assert.Null(u.LockedUntil);
            Assert.Equal(0, u.FailedLoginCount);
            Assert.True(u.CanSignIn(T0));
        }

        [Fact]
        public void ChangeRole_Admin_SetsIsAdmin()
        {
            var u = NewUser();
            u.ChangeRole(Role.Admin);
            Assert.True(u.IsAdmin);
            u.ChangeRole(Role.User);
            Assert.False(u.IsAdmin);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(3)]
        [InlineData(-1)]
        public void ChangeRole_UndefinedEnum_ThrowsInvalidValue(int raw)
        {
            DomainTestHelper.AssertCode(DomainErrorCodes.InvalidValue, () => NewUser().ChangeRole((Role)raw));
        }

        [Fact]
        public void UpdateProfile_Valid_TrimsUserNameAndLowercasesEmail()
        {
            var u = NewUser();
            u.UpdateProfile("  alice_new ", "  Alice.New@Example.COM ");

            Assert.Equal("alice_new", u.UserName);
            Assert.Equal("alice.new@example.com", u.Email);
        }

        [Fact]
        public void UpdateProfile_MalformedEmail_ThrowsWithoutMutatingUserName()
        {
            var u = NewUser();

            DomainTestHelper.AssertCode(DomainErrorCodes.EmailInvalid, () => u.UpdateProfile("alice_new", "bad-email"));

            Assert.Equal("alice", u.UserName);
            Assert.Equal("alice@example.com", u.Email);
        }
    }
}
