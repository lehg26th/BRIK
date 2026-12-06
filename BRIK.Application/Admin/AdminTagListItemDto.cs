using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace BRIK.Application.Admin
{
    /// <summary>Summary row of one tag in /Admin/Tags.aspx (F-41).</summary>
    public sealed class AdminTagListItemDto
    {
        private static readonly IReadOnlyList<string> EmptyTitles =
            new ReadOnlyCollection<string>(new string[0]);

        public int Id { get; set; }
        public string Name { get; set; }
        public int ProblemCount { get; set; }
        public IReadOnlyList<string> ProblemTitles { get; set; } = EmptyTitles;
        public DateTime CreatedAt { get; set; }
    }
}
