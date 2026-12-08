namespace BRIK.Application.Accounts
{
    public sealed class RegisterRequest
    {
        public RegisterRequest()
        {
        }

        public RegisterRequest(string userName, string email, string p, string cp, string ipAddress)
        {
            UserName = userName;
            Email = email;
            Password = p;
            ConfirmPassword = cp;
            IpAddress = ipAddress;
        }

        public string UserName { get; set; }
        public string Email { get; set; }
        public string Password { get; set; }
        public string ConfirmPassword { get; set; }
        public string IpAddress { get; set; }
    }
}
