using System;

namespace BRIK.Application.Admin
{
    /// <summary>Summary row of one tag in /Admin/Tags.aspx (F-41).</summary>
    public sealed class AdminTagListItemDto
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public int ProblemCount { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
