using System;
using System.Linq;
using System.Threading.Tasks;
using BRIK.Application.Abstractions;
using BRIK.Infrastructure.Security;
using Xunit;

namespace BRIK.Tests.Infrastructure.Security
{
    public sealed class MemoryRateLimiterTests
    {
        private static readonly TimeSpan Window = TimeSpan.FromMinutes(15);
        private const string Key = "login:ip:1.2.3.4";

        [Fact]
        public void TryAcquire_AllowsUpToLimitWithinWindow_ThenBlocks()
        {
            var limiter = CreateLimiter(out FakeClock _);

            for (int i = 0; i < 3; i++)
            {
                Assert.True(limiter.TryAcquire(Key, 3, Window));
            }

            Assert.False(limiter.TryAcquire(Key, 3, Window));
        }

        [Fact]
        public void TryAcquire_WhenDenied_DoesNotCountExtra()
        {
            var limiter = CreateLimiter(out FakeClock _);
            for (int i = 0; i < 3; i++) limiter.TryAcquire(Key, 3, Window);

            for (int i = 0; i < 10; i++) Assert.False(limiter.TryAcquire(Key, 3, Window));

            limiter.Release(Key);
            Assert.True(limiter.TryAcquire(Key, 3, Window));
            Assert.False(limiter.TryAcquire(Key, 3, Window));
        }

        [Fact]
        public void TryAcquire_TracksEachKeySeparately()
        {
            var limiter = CreateLimiter(out FakeClock _);
            for (int i = 0; i < 3; i++) limiter.TryAcquire(Key, 3, Window);

            Assert.False(limiter.TryAcquire(Key, 3, Window));
            Assert.True(limiter.TryAcquire("login:ip:5.6.7.8", 3, Window));
        }

        [Fact]
        public void TryAcquire_JustBeforeWindowEnds_StillBlocked()
        {
            var limiter = CreateLimiter(out FakeClock clock);
            for (int i = 0; i < 3; i++) limiter.TryAcquire(Key, 3, Window);

            clock.UtcNow = clock.UtcNow.Add(Window).AddTicks(-1);

            Assert.False(limiter.TryAcquire(Key, 3, Window));
        }

        [Fact]
        public void TryAcquire_WhenWindowExpired_ResetsCounter()
        {
            var limiter = CreateLimiter(out FakeClock clock);
            for (int i = 0; i < 3; i++) limiter.TryAcquire(Key, 3, Window);

            clock.UtcNow = clock.UtcNow.Add(Window);

            for (int i = 0; i < 3; i++) Assert.True(limiter.TryAcquire(Key, 3, Window));
            Assert.False(limiter.TryAcquire(Key, 3, Window));
        }

        [Fact]
        public void TryAcquire_UsesFixedWindowFromFirstAcquire()
        {
            var limiter = CreateLimiter(out FakeClock clock);
            limiter.TryAcquire(Key, 1, Window);

            clock.UtcNow = clock.UtcNow.AddMinutes(14);
            Assert.False(limiter.TryAcquire(Key, 1, Window));

            clock.UtcNow = clock.UtcNow.AddMinutes(1);
            Assert.True(limiter.TryAcquire(Key, 1, Window));
        }

        [Fact]
        public void TryAcquire_ManyExpiredBucketsOverTime_DoesNotAffectResults()
        {
            var limiter = CreateLimiter(out FakeClock clock);
            for (int i = 0; i < 200; i++)
            {
                limiter.TryAcquire("login:ip:10.0.0." + i, 1, Window);
            }

            clock.UtcNow = clock.UtcNow.AddMinutes(30);

            Assert.True(limiter.TryAcquire("login:ip:10.0.0.1", 1, Window));
            Assert.False(limiter.TryAcquire("login:ip:10.0.0.1", 1, Window));
            Assert.True(limiter.TryAcquire("login:ip:10.0.0.199", 1, Window));
        }

        [Fact]
        public void TryAcquire_ConcurrentCallsOnSameKey_GrantsExactlyLimit()
        {
            var limiter = CreateLimiter(out FakeClock _);
            int granted = 0;

            Parallel.For(0, 200, new ParallelOptions { MaxDegreeOfParallelism = 32 }, i =>
            {
                if (limiter.TryAcquire(Key, 20, Window)) System.Threading.Interlocked.Increment(ref granted);
            });

            Assert.Equal(20, granted);
        }

        [Fact]
        public void TryAcquire_ConcurrentCallsOnDifferentKeys_AreIndependent()
        {
            var limiter = CreateLimiter(out FakeClock _);
            int granted = 0;

            Parallel.For(0, 400, new ParallelOptions { MaxDegreeOfParallelism = 32 }, i =>
            {
                if (limiter.TryAcquire("key:" + (i % 4), 5, Window)) System.Threading.Interlocked.Increment(ref granted);
            });

            Assert.Equal(20, granted);
        }

        [Fact]
        public void Release_GivesBackOneSlot()
        {
            var limiter = CreateLimiter(out FakeClock _);
            for (int i = 0; i < 3; i++) limiter.TryAcquire(Key, 3, Window);
            Assert.False(limiter.TryAcquire(Key, 3, Window));

            limiter.Release(Key);

            Assert.True(limiter.TryAcquire(Key, 3, Window));
            Assert.False(limiter.TryAcquire(Key, 3, Window));
        }

        [Fact]
        public void Release_DoesNotResetWholeWindow()
        {
            var limiter = CreateLimiter(out FakeClock _);
            for (int i = 0; i < 3; i++) limiter.TryAcquire(Key, 3, Window);

            limiter.Release(Key);

            Assert.True(limiter.TryAcquire(Key, 3, Window));
            Assert.False(limiter.TryAcquire(Key, 3, Window));
        }

        [Fact]
        public void Release_MoreTimesThanAcquired_DoesNotGoNegative()
        {
            var limiter = CreateLimiter(out FakeClock _);
            limiter.TryAcquire(Key, 2, Window);

            for (int i = 0; i < 10; i++) limiter.Release(Key);

            Assert.True(limiter.TryAcquire(Key, 2, Window));
            Assert.True(limiter.TryAcquire(Key, 2, Window));
            Assert.False(limiter.TryAcquire(Key, 2, Window));
        }

        [Fact]
        public void Release_AfterWindowExpired_HasNoEffectOnNewWindow()
        {
            var limiter = CreateLimiter(out FakeClock clock);
            limiter.TryAcquire(Key, 2, Window);

            clock.UtcNow = clock.UtcNow.Add(Window);
            limiter.Release(Key);

            Assert.True(limiter.TryAcquire(Key, 2, Window));
            Assert.True(limiter.TryAcquire(Key, 2, Window));
            Assert.False(limiter.TryAcquire(Key, 2, Window));
        }

        [Fact]
        public void Release_ReleasedOnlyAffectsItsOwnKey()
        {
            var limiter = CreateLimiter(out FakeClock _);
            limiter.TryAcquire(Key, 1, Window);
            limiter.TryAcquire("other", 1, Window);

            limiter.Release("other");

            Assert.False(limiter.TryAcquire(Key, 1, Window));
            Assert.True(limiter.TryAcquire("other", 1, Window));
        }

        [Fact]
        public void Release_UnknownKey_DoesNotThrow()
        {
            var limiter = CreateLimiter(out FakeClock _);

            limiter.Release("never-seen");

            Assert.True(limiter.TryAcquire("never-seen", 1, Window));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void Release_WithBlankKey_Throws(string key)
        {
            var limiter = CreateLimiter(out FakeClock _);

            Assert.ThrowsAny<ArgumentException>(() => limiter.Release(key));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void TryAcquire_WithBlankKey_Throws(string key)
        {
            var limiter = CreateLimiter(out FakeClock _);

            Assert.ThrowsAny<ArgumentException>(() => limiter.TryAcquire(key, 1, Window));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public void TryAcquire_WithNonPositiveLimit_Throws(int limit)
        {
            var limiter = CreateLimiter(out FakeClock _);

            Assert.ThrowsAny<ArgumentException>(() => limiter.TryAcquire(Key, limit, Window));
        }

        [Fact]
        public void TryAcquire_WithNonPositiveWindow_Throws()
        {
            var limiter = CreateLimiter(out FakeClock _);

            Assert.ThrowsAny<ArgumentException>(() => limiter.TryAcquire(Key, 1, TimeSpan.Zero));
            Assert.ThrowsAny<ArgumentException>(() => limiter.TryAcquire(Key, 1, TimeSpan.FromSeconds(-1)));
        }

        private static MemoryRateLimiter CreateLimiter(out FakeClock clock)
        {
            clock = new FakeClock(new DateTime(2026, 12, 3, 10, 0, 0, DateTimeKind.Utc));
            return new MemoryRateLimiter(clock);
        }

        private sealed class FakeClock : IClock
        {
            public FakeClock(DateTime utcNow)
            {
                UtcNow = utcNow;
            }

            public DateTime UtcNow { get; set; }
        }
    }
}
