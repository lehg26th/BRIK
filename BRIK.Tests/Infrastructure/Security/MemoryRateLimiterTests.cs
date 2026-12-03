using System;
using BRIK.Application.Abstractions;
using BRIK.Infrastructure.Security;
using Xunit;

namespace BRIK.Tests.Infrastructure.Security
{
    public sealed class MemoryRateLimiterTests
    {
        [Fact]
        public void TryAcquire_AllowsUpToLimitWithinWindow_ThenBlocks()
        {
            var clock = new FakeClock(new DateTime(2026, 12, 3, 10, 0, 0, DateTimeKind.Utc));
            var limiter = new MemoryRateLimiter(clock);
            var window = TimeSpan.FromMinutes(15);

            for (int i = 0; i < 3; i++)
            {
                Assert.True(limiter.TryAcquire("login:ip:1.2.3.4", 3, window));
            }

            Assert.False(limiter.TryAcquire("login:ip:1.2.3.4", 3, window));
            Assert.True(limiter.TryAcquire("login:ip:5.6.7.8", 3, window));

            clock.UtcNow = clock.UtcNow.AddMinutes(15);
            Assert.True(limiter.TryAcquire("login:ip:1.2.3.4", 3, window));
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
