using BRIK.Domain.Enums;

namespace BRIK.Application.Accounts
{
    /// <summary>
    /// Minimal user state checked per request to revoke sessions of locked accounts (F-09, GĐ-04)
    /// and reflect server-side role changes immediately.
    /// </summary>
    public sealed class ActiveUserStateDto
    {
        public int UserId { get; set; }

        public string UserName { get; set; }

        public Role Role { get; set; }

        public bool IsLocked { get; set; }

        public StreakSummaryDto Streak { get; set; }
    }
}
