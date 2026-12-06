namespace BRIK.Application.Admin
{
    /// <summary>Stable error codes for Admin user management use cases (F-42, Q-12, GĐ-18).</summary>
    public static class AdminUserErrorCodes
    {
        public const string UserNotFound = "AdminUser.UserNotFound";
        public const string CannotLockSelf = "AdminUser.CannotLockSelf";
        public const string CannotChangeOwnRole = "AdminUser.CannotChangeOwnRole";
        public const string LastActiveAdmin = "AdminUser.LastActiveAdmin";
        public const string InvalidLockDuration = "admin.user.invalid_lock_duration";
    }
}
