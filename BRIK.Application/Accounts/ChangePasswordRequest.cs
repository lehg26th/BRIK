namespace BRIK.Application.Accounts
{
    /// <summary>Target user is always taken from <see cref="Abstractions.ICurrentUser"/>, never from the request.</summary>
    public sealed class ChangePasswordRequest
    {
        public ChangePasswordRequest(string currentPassword, string newPassword, string confirmNewPassword)
        {
            CurrentPassword = currentPassword;
            NewPassword = newPassword;
            ConfirmNewPassword = confirmNewPassword;
        }

        public string CurrentPassword { get; private set; }

        public string NewPassword { get; private set; }

        public string ConfirmNewPassword { get; private set; }
    }
}
