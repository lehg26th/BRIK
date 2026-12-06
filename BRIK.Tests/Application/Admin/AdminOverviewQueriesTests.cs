using System;
using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Abstractions;
using BRIK.Application.Admin;
using BRIK.Application.Common;
using BRIK.Tests.TestUtilities;
using Xunit;

namespace BRIK.Tests.Application.Admin
{
    public sealed class AdminOverviewQueriesTests
    {
        [Fact]
        public void Constructor_NullCurrentUser_ThrowsArgumentNullException()
        {
            var store = new StubReadStore();

            ArgumentNullException ex = Assert.Throws<ArgumentNullException>(
                () => new AdminOverviewQueries(null, store));

            Assert.Equal("currentUser", ex.ParamName);
        }

        [Fact]
        public void Constructor_NullReadStore_ThrowsArgumentNullException()
        {
            ArgumentNullException ex = Assert.Throws<ArgumentNullException>(
                () => new AdminOverviewQueries(AdminUser(), null));

            Assert.Equal("readStore", ex.ParamName);
        }

        [Fact]
        public async Task GetOverviewAsync_WhenRegularUser_ReturnsForbiddenWithoutCallingStore()
        {
            var store = new StubReadStore();
            var queries = new AdminOverviewQueries(RegularUser(), store);

            Result<AdminOverviewDto> result = await queries.GetOverviewAsync(CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.Forbidden, result.Error.Type);
            Assert.Equal(0, store.CallCount);
        }

        [Fact]
        public async Task GetOverviewAsync_WhenGuest_ReturnsForbiddenWithoutCallingStore()
        {
            var store = new StubReadStore();
            var queries = new AdminOverviewQueries(GuestUser(), store);

            Result<AdminOverviewDto> result = await queries.GetOverviewAsync(CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.Forbidden, result.Error.Type);
            Assert.Equal(0, store.CallCount);
        }

        [Fact]
        public async Task GetOverviewAsync_WhenAuthenticatedNullUserIdWithoutAdminRole_ReturnsForbiddenWithoutCallingStore()
        {
            var store = new StubReadStore();
            var nullIdentityUser = new StubCurrentUser(true, null, null, false);
            var queries = new AdminOverviewQueries(nullIdentityUser, store);

            Result<AdminOverviewDto> result = await queries.GetOverviewAsync(CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.Forbidden, result.Error.Type);
            Assert.Equal(0, store.CallCount);
        }

        [Fact]
        public async Task GetOverviewAsync_WhenUnauthenticatedEvenWithIsAdminTrue_ReturnsForbiddenWithoutCallingStore()
        {
            var store = new StubReadStore();
            var unauthenticatedAdmin = new StubCurrentUser(false, 1, "admin", true);
            var queries = new AdminOverviewQueries(unauthenticatedAdmin, store);

            Result<AdminOverviewDto> result = await queries.GetOverviewAsync(CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.Forbidden, result.Error.Type);
            Assert.Equal(0, store.CallCount);
        }

        [Fact]
        public async Task GetOverviewAsync_WhenAdmin_CallsStoreOnceAndReturnsDto()
        {
            var expected = new AdminOverviewDto
            {
                TotalProblems = 27,
                PublishedProblems = 25,
                DraftProblems = 1,
                ArchivedProblems = 1,
                TotalUsers = 12,
                AdminUsers = 2,
                LockedUsers = 1,
                TotalTags = 12,
                TotalSubmitCount = 40,
                CompletedSubmitCount = 38,
                AcceptedSubmitCount = 25,
                PendingCount = 1,
                RunningCount = 1,
                DbLatencyMs = 4,
                CheckedAtUtc = DomainTestHelper.Now
            };
            var store = new StubReadStore { OverviewResult = expected };
            var queries = new AdminOverviewQueries(AdminUser(), store);

            Result<AdminOverviewDto> result = await queries.GetOverviewAsync(CancellationToken.None);

            Assert.True(result.IsSuccess);
            Assert.Same(expected, result.Value);
            Assert.Equal(1, store.CallCount);
        }

        [Fact]
        public async Task GetOverviewAsync_WhenAdmin_ForwardsCancellationTokenToStore()
        {
            var store = new StubReadStore { OverviewResult = new AdminOverviewDto() };
            var queries = new AdminOverviewQueries(AdminUser(), store);

            using (var cts = new CancellationTokenSource())
            {
                Result<AdminOverviewDto> result = await queries.GetOverviewAsync(cts.Token);

                Assert.True(result.IsSuccess);
                Assert.Equal(1, store.CallCount);
                Assert.Equal(cts.Token, store.LastCancellationToken);
            }
        }

        [Theory]
        [InlineData(0, 0, 0)]
        [InlineData(0, 5, 0)]
        [InlineData(1, 2, 50)]
        [InlineData(1, 3, 33)]
        [InlineData(2, 3, 67)]
        [InlineData(1, 8, 13)]
        [InlineData(3, 3, 100)]
        public void AdminOverviewDto_AcceptanceRatePercent_RoundsAwayFromZero(
            int acceptedCount,
            int completedCount,
            int expectedPercent)
        {
            var dto = new AdminOverviewDto
            {
                AcceptedSubmitCount = acceptedCount,
                CompletedSubmitCount = completedCount
            };

            Assert.Equal(expectedPercent, dto.AcceptanceRatePercent);
        }

        private static ICurrentUser AdminUser()
        {
            return new StubCurrentUser(true, 1, "admin", true);
        }

        private static ICurrentUser RegularUser()
        {
            return new StubCurrentUser(true, 2, "alice", false);
        }

        private static ICurrentUser GuestUser()
        {
            return new StubCurrentUser(false, null, null, false);
        }

        private sealed class StubReadStore : IAdminOverviewReadStore
        {
            public int CallCount { get; private set; }
            public CancellationToken LastCancellationToken { get; private set; }
            public AdminOverviewDto OverviewResult { get; set; } = new AdminOverviewDto();

            public Task<AdminOverviewDto> GetOverviewAsync(CancellationToken cancellationToken)
            {
                CallCount++;
                LastCancellationToken = cancellationToken;
                return Task.FromResult(OverviewResult);
            }
        }

        private sealed class StubCurrentUser : ICurrentUser
        {
            public StubCurrentUser(bool authenticated, int? userId, string userName, bool isAdmin)
            {
                IsAuthenticated = authenticated;
                UserId = userId;
                UserName = userName;
                IsAdmin = isAdmin;
            }

            public bool IsAuthenticated { get; private set; }
            public int? UserId { get; private set; }
            public string UserName { get; private set; }
            public bool IsAdmin { get; private set; }
        }
    }
}
