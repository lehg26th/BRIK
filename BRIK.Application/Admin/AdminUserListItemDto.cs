using System;
using BRIK.Domain.Enums;

namespace BRIK.Application.Admin
{
    /// <summary>Summary row of one user account in /Admin/Users.aspx (F-42).</summary>
    public sealed class AdminUserListItemDto
    {
        public int Id { get; set; }
        public string UserName { get; set; }
        public string Email { get; set; }
        public Role Role { get; set; }
        public bool IsLocked { get; set; }
        public bool IsTemporarilyLocked { get; set; }
        public DateTime? LockedUntil { get; set; }
        public int SolvedCount { get; set; }
        public int SubmissionCount { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
