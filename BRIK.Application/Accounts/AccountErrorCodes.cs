namespace BRIK.Application.Accounts
{
    public static class AccountErrorCodes
    {
        public const string RequestRequired = "Account.RequestRequired";
        public const string UserNameInvalid = "Account.UserNameInvalid";
        public const string EmailInvalid = "Account.EmailInvalid";
        public const string PasswordInvalid = "Account.PasswordInvalid";
        public const string PasswordMismatch = "Account.PasswordMismatch";
        public const string UserNameTaken = "Account.UserNameTaken";
        public const string EmailTaken = "Account.EmailTaken";
        public const string UserNameOrEmailTaken = "Account.UserNameOrEmailTaken";
        public const string InvalidCredentials = "Account.InvalidCredentials";
        public const string CurrentPasswordWrong = "Account.CurrentPasswordWrong";
        public const string AccountLocked = "Account.AccountLocked";
        public const string RateLimited = "Account.RateLimited";
    }
}
