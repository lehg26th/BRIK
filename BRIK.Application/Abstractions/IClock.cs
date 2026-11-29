using System;

namespace BRIK.Application.Abstractions
{
    /// <summary>Source of the current time. Always UTC; replaced by a fake clock in tests.</summary>
    public interface IClock
    {
        DateTime UtcNow { get; }
    }
}
