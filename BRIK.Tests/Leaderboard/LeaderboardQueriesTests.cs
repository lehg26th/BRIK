using System;
using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Abstractions;
using BRIK.Application.Common;
using BRIK.Application.Leaderboard;
using BRIK.Domain.Enums;
using Xunit;

namespace BRIK.Tests.Leaderboard
{
    public sealed class LeaderboardQueriesTests
    {
        [Fact]
        public void GetPage_ClampsNegativeSkipAndOversizedTake()
        {
            var store = new StubLeaderboardReadStore();
            var user = new StubCurrentUser(null);
            var queries = new LeaderboardQueries(store, user);

            queries.GetPage(-5, 999);

            Assert.Equal(0, store.LastSkip);
            Assert.Equal(LeaderboardQueries.MaxPageSize, store.LastTake);
        }

        [Fact]
        public async Task GetCurrentUserRankAsync_Guest_ReturnsNullWithoutCallingStore()
        {
            var store = new StubLeaderboardReadStore();
            var user = new StubCurrentUser(null);
            var queries = new LeaderboardQueries(store, user);

            UserRankSummaryDto result = await queries.GetCurrentUserRankAsync(CancellationToken.None);

            Assert.Null(result);
            Assert.Null(store.LastUserId);
        }

        [Fact]
        public async Task GetCurrentUserRankAsync_Authenticated_QueriesCurrentUserId()
        {
            var store = new StubLeaderboardReadStore
            {
                UserRankToReturn = new UserRankSummaryDto
                {
                    Rank = 17,
                    UserId = 42,
                    UserName = "an_le",
                    EasyCount = 2,
                    MediumCount = 1,
                    HardCount = 0,
                    TotalPoints = 4
                }
            };
            var user = new StubCurrentUser(42);
            var queries = new LeaderboardQueries(store, user);

            UserRankSummaryDto result = await queries.GetCurrentUserRankAsync(CancellationToken.None);

            Assert.NotNull(result);
            Assert.Equal(42, store.LastUserId);
            Assert.Equal(17, result.Rank);
            Assert.Equal(4, result.TotalPoints);
        }

        private sealed class StubLeaderboardReadStore : ILeaderboardReadStore
        {
            public int LastSkip { get; private set; }
            public int LastTake { get; private set; }
            public int? LastUserId { get; private set; }
            public UserRankSummaryDto UserRankToReturn { get; set; }

            public PagedResult<LeaderboardEntryDto> GetPage(int skip, int take)
            {
                LastSkip = skip;
                LastTake = take;
                return new PagedResult<LeaderboardEntryDto>(Array.Empty<LeaderboardEntryDto>(), 0);
            }

            public Task<UserRankSummaryDto> GetUserRankAsync(int userId, CancellationToken cancellationToken)
            {
                LastUserId = userId;
                return Task.FromResult(UserRankToReturn);
            }
        }

        private sealed class StubCurrentUser : ICurrentUser
        {
            private readonly int? _userId;

            public StubCurrentUser(int? userId)
            {
                _userId = userId;
            }

            public bool IsAuthenticated
            {
                get { return _userId.HasValue; }
            }

            public int? UserId
            {
                get { return _userId; }
            }

            public string UserName
            {
                get { return _userId.HasValue ? "user" : null; }
            }

            public bool IsAdmin
            {
                get { return false; }
            }
        }
    }
}
