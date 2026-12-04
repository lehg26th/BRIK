using System;
using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Abstractions;
using BRIK.Application.Statistics;
using Xunit;

namespace BRIK.Tests.Application.Statistics
{
    public class StatsServiceTests
    {
        private sealed class StubStatsReadStore : IStatsReadStore
        {
            public SiteStatsDto Result { get; set; }
            public CancellationToken SeenToken { get; private set; }

            public Task<SiteStatsDto> GetSiteStatsAsync(CancellationToken cancellationToken)
            {
                SeenToken = cancellationToken;
                return Task.FromResult(Result);
            }
        }

        [Fact]
        public void Ctor_NullStore_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new StatsService(null));
        }

        [Fact]
        public async Task GetSiteStatsAsync_DelegatesToReadStoreWithCancellationToken()
        {
            var expected = new SiteStatsDto
            {
                TotalProblems = 12,
                EasyProblems = 5,
                MediumProblems = 4,
                HardProblems = 3,
                Languages = new[] { "C#", "Python 3", "C++17" },
                JudgedSubmissions = 42,
                RankedUsers = 7
            };
            var store = new StubStatsReadStore { Result = expected };
            var service = new StatsService(store);
            using (var cts = new CancellationTokenSource())
            {
                SiteStatsDto actual = await service.GetSiteStatsAsync(cts.Token);

                Assert.Same(expected, actual);
                Assert.Equal(cts.Token, store.SeenToken);
            }
        }
    }
}
