using System;
using BRIK.Domain.Common;
using BRIK.Domain.Enums;

namespace BRIK.Domain.Entities
{
    /// <summary>
    /// Account aggregate root. Owns role changes, admin lock and the failed-login lockout policy.
    /// Uniqueness of UserName/Email is a DB/Application rule.
    /// </summary>
    public class User : BaseEntity
    {
        public const int MaxUserNameLength = 50;
        public const int MaxEmailLength = 256;
        public const int MaxPasswordHashLength = 512;

        /// <summary>Failed attempts inside <see cref="FailedLoginWindow"/> that trigger a lockout.</summary>
        public const int MaxFailedLoginAttempts = 5;
        public static readonly TimeSpan FailedLoginWindow = TimeSpan.FromMinutes(15);
        public static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(15);

        protected User() { }   // EF6

        public string UserName { get; private set; }

        /// <summary>Stored trimmed and lower-cased.</summary>
        public string Email { get; private set; }

        /// <summary>PBKDF2 hash produced by IPasswordHasher; never plaintext.</summary>
        public string PasswordHash { get; private set; }

        public Role Role { get; private set; }

        /// <summary>Locked by an Admin; lasts until <see cref="Unlock"/>.</summary>
        public bool IsLocked { get; private set; }

        /// <summary>End of the temporary lockout after too many failed logins.</summary>
        public DateTime? LockedUntil { get; private set; }

        public int FailedLoginCount { get; private set; }

        /// <summary>Time of the first failed attempt in the current window.</summary>
        public DateTime? FailedLoginWindowStart { get; private set; }

        public bool IsAdmin
        {
            get { return Role == Role.Admin; }
        }

        /// <summary>Self-registration. Role is always <see cref="Enums.Role.User"/>.</summary>
        public static User Register(string userName, string email, string passwordHash, DateTime now)
        {
            return new User
            {
                UserName = Guard.RequiredTrimmed(userName, MaxUserNameLength, "User name"),
                Email = NormalizeEmail(email),
                PasswordHash = ValidateHash(passwordHash),
                Role = Role.User,
                IsLocked = false,
                CreatedAt = now
            };
        }

        public void ChangePassword(string newPasswordHash)
        {
            PasswordHash = ValidateHash(newPasswordHash);
        }

        /// <summary>Updates user name and normalized email atomically after application-level validation.</summary>
        public void UpdateProfile(string userName, string email)
        {
            string normalizedUserName = Guard.RequiredTrimmed(userName, MaxUserNameLength, "User name");
            string normalizedEmail = NormalizeEmail(email);

            UserName = normalizedUserName;
            Email = normalizedEmail;
        }

        /// <summary>
        /// Records a failed login. The 5th failure within 15 minutes sets
        /// <see cref="LockedUntil"/> = now + 15' and starts a new window. Ignored while already locked out
        /// (an attacker cannot extend the lock indefinitely).
        /// </summary>
        public void RegisterFailedLogin(DateTime now)
        {
            if (IsTemporarilyLocked(now)) return;

            if (!FailedLoginWindowStart.HasValue || now - FailedLoginWindowStart.Value >= FailedLoginWindow)
            {
                FailedLoginWindowStart = now;
                FailedLoginCount = 0;
            }

            FailedLoginCount++;

            if (FailedLoginCount >= MaxFailedLoginAttempts)
            {
                LockedUntil = now + LockoutDuration;
                ResetFailedLoginCounter();
            }
        }

        public void RegisterSuccessfulLogin()
        {
            ResetFailedLoginCounter();
        }

        public bool IsTemporarilyLocked(DateTime now)
        {
            return LockedUntil.HasValue && LockedUntil.Value > now;
        }

        /// <summary>False when locked by an Admin or temporarily locked out.</summary>
        public bool CanSignIn(DateTime now)
        {
            return !IsLocked && !IsTemporarilyLocked(now);
        }

        /// <summary>Admin lock. "Admin cannot lock self" is checked in Application.</summary>
        public void Lock()
        {
            IsLocked = true;
        }

        public void TemporaryLock(DateTime lockedUntilUtc, DateTime now)
        {
            if (lockedUntilUtc <= now)
            {
                throw new DomainException(
                    DomainErrorCodes.InvalidValue,
                    "Thời điểm kết thúc tạm khóa phải sau thời điểm hiện tại.");
            }

            LockedUntil = lockedUntilUtc;
        }

        /// <summary>Removes the admin lock and any temporary lockout.</summary>
        public void Unlock()
        {
            IsLocked = false;
            LockedUntil = null;
            ResetFailedLoginCounter();
        }

        /// <summary>The only way to change a role. "Admin cannot demote self" is checked in Application.</summary>
        public void ChangeRole(Role newRole)
        {
            Role = Guard.DefinedEnum(newRole, "Role");
        }

        private void ResetFailedLoginCounter()
        {
            FailedLoginCount = 0;
            FailedLoginWindowStart = null;
        }

        private static string NormalizeEmail(string email)
        {
            var value = Guard.RequiredTrimmed(email, MaxEmailLength, "Email").ToLowerInvariant();

            // Light structural check only; full format validation is done by Validation Controls/Application.
            var at = value.IndexOf('@');
            if (at <= 0 || at != value.LastIndexOf('@') || at == value.Length - 1 || value.IndexOf(' ') >= 0)
                throw new DomainException(DomainErrorCodes.EmailInvalid, "Email is not valid.");
            return value;
        }

        private static string ValidateHash(string passwordHash)
        {
            return Guard.RequiredVerbatim(passwordHash, MaxPasswordHashLength, "Password hash");
        }
    }
}
