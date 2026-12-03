using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using BRIK.Application.Abstractions;

namespace BRIK.Infrastructure.Security
{
    /// <summary>
    /// Thread-safe in-memory fixed-window rate limiter (F-08) using IClock for deterministic testing.
    /// </summary>
    public sealed class MemoryRateLimiter : IRateLimiter
    {
        private const int CleanupThreshold = 4096;

        private readonly IClock _clock;
        private readonly ConcurrentDictionary<string, WindowState> _buckets =
            new ConcurrentDictionary<string, WindowState>(StringComparer.Ordinal);

        public MemoryRateLimiter(IClock clock)
        {
            if (clock == null) throw new ArgumentNullException("clock");
            _clock = clock;
        }

        public bool TryAcquire(string key, int limit, TimeSpan window)
        {
            if (string.IsNullOrWhiteSpace(key)) throw new ArgumentException("Rate limit key is required.", "key");
            if (limit <= 0) throw new ArgumentOutOfRangeException("limit", "Limit must be positive.");
            if (window <= TimeSpan.Zero) throw new ArgumentOutOfRangeException("window", "Window must be positive.");

            DateTime now = _clock.UtcNow;

            if (_buckets.Count > CleanupThreshold)
            {
                PruneExpired(now);
            }

            WindowState state = _buckets.GetOrAdd(key, _ => new WindowState(now, window));
            lock (state)
            {
                if (now >= state.ExpiresAt)
                {
                    state.Count = 1;
                    state.ExpiresAt = now + window;
                    return true;
                }

                if (state.Count >= limit)
                {
                    return false;
                }

                state.Count++;
                return true;
            }
        }

        private void PruneExpired(DateTime now)
        {
            foreach (KeyValuePair<string, WindowState> entry in _buckets)
            {
                WindowState state = entry.Value;
                bool expired;
                lock (state)
                {
                    expired = now >= state.ExpiresAt;
                }

                if (expired)
                {
                    WindowState removed;
                    _buckets.TryRemove(entry.Key, out removed);
                }
            }
        }

        private sealed class WindowState
        {
            public WindowState(DateTime now, TimeSpan window)
            {
                Count = 0;
                ExpiresAt = now + window;
            }

            public int Count;
            public DateTime ExpiresAt;
        }
    }
}
