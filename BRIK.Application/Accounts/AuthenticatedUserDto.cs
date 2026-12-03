using BRIK.Domain.Enums;

namespace BRIK.Application.Accounts
{
    public sealed class AuthenticatedUserDto
    {
        public AuthenticatedUserDto(int id, string userName, Role role, bool rememberMe)
        {
            Id = id;
            UserName = userName;
            Role = role;
            RememberMe = rememberMe;
        }

        public int Id { get; private set; }
        public string UserName { get; private set; }
        public Role Role { get; private set; }
        public bool RememberMe { get; private set; }
    }
}
