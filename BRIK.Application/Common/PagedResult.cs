using System;
using System.Collections.Generic;

namespace BRIK.Application.Common
{
    /// <summary>
    /// One page of query results together with the total matching item count (before Skip/Take).
    /// </summary>
    public sealed class PagedResult<T>
    {
        public PagedResult(IReadOnlyList<T> items, int total)
        {
            if (items == null) throw new ArgumentNullException("items");
            if (total < 0) throw new ArgumentOutOfRangeException("total", "Total count cannot be negative.");

            Items = items;
            Total = total;
        }

        public IReadOnlyList<T> Items { get; private set; }

        public int Total { get; private set; }
    }
}
