namespace BRIK.Application.Accounts
{
    /// <summary>
    /// Input for updating the signed-in user's user name and email.
    /// Target user is always taken from <see cref="Abstractions.ICurrentUser"/>, never from the request.
    /// </summary>
    public sealed class UpdateProfileRequest
    {
        public UpdateProfileRequest(string userName, string email, string currentPassword)
        {
            UserName = userName;
            Email = email;
            CurrentPassword = currentPassword;
        }

        public string UserName { get; private set; }

        public string Email { get; private set; }

        public string CurrentPassword { get; private set; }
    }
}
