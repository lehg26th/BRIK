using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;
using BRIK.Application.Abstractions;

namespace BRIK.Infrastructure.Security
{
    /// <summary>
    /// Thread-safe in-memory fixed-window rate limiter (F-08) using IClock for deterministic testing.
    /// Check and count happen under the bucket lock, so concurrent callers can never exceed the limit.
    /// Expired buckets are pruned only when the dictionary grows past a threshold, and at most once per
    /// <see cref="PruneInterval"/>, so a large dictionary is not scanned on every request.
    /// Must be registered as a singleton; counters are lost on app pool recycle (documented limitation).
    /// </summary>
    public sealed class MemoryRateLimiter : IRateLimiter
    {
        private const int CleanupThreshold = 4096;
        private static readonly TimeSpan PruneInterval = TimeSpan.FromMinutes(1);

        private readonly IClock _clock;
        private readonly ConcurrentDictionary<string, WindowState> _buckets =
            new ConcurrentDictionary<string, WindowState>(StringComparer.Ordinal);

        private long _lastPruneTicks;

        public MemoryRateLimiter(IClock clock)
        {
            if (clock == null) throw new ArgumentNullException("clock");
            _clock = clock;
            _lastPruneTicks = DateTime.MinValue.Ticks;
        }

        public bool TryAcquire(string key, int limit, TimeSpan window)
        {
            ValidateKey(key);
            if (limit <= 0) throw new ArgumentOutOfRangeException("limit", "Limit must be positive.");
            if (window <= TimeSpan.Zero) throw new ArgumentOutOfRangeException("window", "Window must be positive.");

            DateTime now = _clock.UtcNow;
            PruneIfDue(now);

            while (true)
            {
                WindowState state = _buckets.GetOrAdd(key, _ => new WindowState(now + window));
                lock (state)
                {
                    if (state.Removed)
                    {
                        // Pruned between GetOrAdd and lock: retry on the bucket now in the dictionary.
                        continue;
                    }

                    if (now >= state.ExpiresAt)
                    {
                        state.Count = 0;
                        state.ExpiresAt = now + window;
                    }

                    if (state.Count >= limit)
                    {
                        return false;
                    }

                    state.Count++;
                    return true;
                }
            }
        }

        public void Release(string key)
        {
            ValidateKey(key);

            WindowState state;
            if (!_buckets.TryGetValue(key, out state))
            {
                return;
            }

            DateTime now = _clock.UtcNow;
            lock (state)
            {
                if (state.Removed || now >= state.ExpiresAt)
                {
                    return;
                }

                if (state.Count > 0)
                {
                    state.Count--;
                }
            }
        }

        private static void ValidateKey(string key)
        {
            if (string.IsNullOrWhiteSpace(key)) throw new ArgumentException("Rate limit key is required.", "key");
        }

        private void PruneIfDue(DateTime now)
        {
            if (_buckets.Count <= CleanupThreshold)
            {
                return;
            }

            long last = Interlocked.Read(ref _lastPruneTicks);
            if (now.Ticks - last < PruneInterval.Ticks)
            {
                return;
            }

            // Only the thread that wins the swap prunes; the others continue without scanning.
            if (Interlocked.CompareExchange(ref _lastPruneTicks, now.Ticks, last) != last)
            {
                return;
            }

            var buckets = (ICollection<KeyValuePair<string, WindowState>>)_buckets;
            foreach (KeyValuePair<string, WindowState> entry in _buckets)
            {
                WindowState state = entry.Value;
                lock (state)
                {
                    if (state.Removed || now < state.ExpiresAt)
                    {
                        continue;
                    }

                    // Removes only this exact bucket (not one that replaced it meanwhile), and marks it so a
                    // caller still holding the reference retries instead of counting on a detached bucket.
                    if (buckets.Remove(entry))
                    {
                        state.Removed = true;
                    }
                }
            }
        }

        private sealed class WindowState
        {
            public WindowState(DateTime expiresAt)
            {
                Count = 0;
                ExpiresAt = expiresAt;
            }

            public int Count;
            public DateTime ExpiresAt;
            public bool Removed;
        }
    }
}
