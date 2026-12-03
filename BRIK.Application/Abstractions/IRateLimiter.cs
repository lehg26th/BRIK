using System;

namespace BRIK.Application.Abstractions
{
    /// <summary>
    /// Fixed-window counter keyed by a string (e.g. "login:ip:1.2.3.4"), used against password guessing (F-08).
    /// A window starts at the first acquired slot and expires at start + window; the first call after that
    /// starts a new, empty window. Check and count happen atomically in <see cref="TryAcquire"/>, so parallel
    /// requests cannot exceed the limit; a caller that does not want an attempt to count (e.g. a successful
    /// sign-in) gives the slot back with <see cref="Release"/>.
    /// The submission limit BR-07 is counted from the Submissions table instead (ISubmissionRepository.CountSinceAsync).
    /// </summary>
    public interface IRateLimiter
    {
        /// <summary>
        /// Atomically takes one slot for <paramref name="key"/>. Returns false, without counting anything,
        /// when <paramref name="limit"/> slots are already taken in the current window.
        /// </summary>
        /// <exception cref="ArgumentException">Blank key, non-positive limit or non-positive window.</exception>
        bool TryAcquire(string key, int limit, TimeSpan window);

        /// <summary>
        /// Gives back one slot of the current window of <paramref name="key"/>. Never goes below zero;
        /// does nothing when the key is unknown or its window has already expired.
        /// </summary>
        /// <exception cref="ArgumentException">Blank key.</exception>
        void Release(string key);
    }
}
