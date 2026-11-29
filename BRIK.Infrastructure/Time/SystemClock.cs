using System;
using BRIK.Application.Abstractions;

namespace BRIK.Infrastructure.Time
{
    /// <summary>Real clock (UTC). Stateless, registered as a singleton.</summary>
    internal sealed class SystemClock : IClock
    {
        public DateTime UtcNow
        {
            get { return DateTime.UtcNow; }
        }
    }
}
