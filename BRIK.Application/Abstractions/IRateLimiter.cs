using System;

namespace BRIK.Application.Abstractions
{
    /// <summary>
    /// Fixed-window counter keyed by a string (e.g. "login:ip:1.2.3.4"), used against password guessing (F-08).
    /// The submission limit BR-07 is counted from the Submissions table instead (ISubmissionRepository.CountSinceAsync).
    /// </summary>
    public interface IRateLimiter
    {
        /// <summary>Records one attempt; false when <paramref name="limit"/> attempts already happened inside <paramref name="window"/>.</summary>
        bool TryAcquire(string key, int limit, TimeSpan window);
    }
}
