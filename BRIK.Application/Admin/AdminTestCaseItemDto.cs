using System;

namespace BRIK.Application.Admin
{
    /// <summary>
    /// Single test case row (sample or hidden) for Admin management only.
    /// Never expose to public pages or non-Admin DTOs.
    /// </summary>
    public sealed class AdminTestCaseItemDto
    {
        public int Id { get; set; }
        public int Order { get; set; }
        public string Input { get; set; }
        public string ExpectedOutput { get; set; }
        public bool IsHidden { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
