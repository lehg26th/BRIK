namespace BRIK.Application.Admin
{
    public static class AdminUserErrorCodes
    {
        public const string UserNotFound = "AdminUser.UserNotFound";
        public const string CannotLockSelf = "AdminUser.CannotLockSelf";
        public const string CannotChangeOwnRole = "AdminUser.CannotChangeOwnRole";
        public const string LastActiveAdmin = "AdminUser.LastActiveAdmin";
        public const string InvalidLockDuration = "admin.user.invalid_lock_duration";
    }
}
