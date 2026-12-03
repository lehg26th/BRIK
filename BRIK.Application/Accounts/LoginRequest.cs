namespace BRIK.Application.Accounts
{
    public sealed class LoginRequest
    {
        public LoginRequest()
        {
        }

        public LoginRequest(string userName, string p, bool rememberMe, string ipAddress)
        {
            UserName = userName;
            Password = p;
            RememberMe = rememberMe;
            IpAddress = ipAddress;
        }

        public string UserName { get; set; }
        public string Password { get; set; }
        public bool RememberMe { get; set; }
        public string IpAddress { get; set; }
    }
}
