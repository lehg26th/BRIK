using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Abstractions;
using BRIK.Application.Admin;
using BRIK.Application.Common;
using BRIK.Application.Statistics;
using Xunit;

namespace BRIK.Tests.Application.Admin
{
    public sealed class AdminAuthorizationTests
    {
        private sealed class StubCurrentUser : ICurrentUser
        {
            public bool IsAuthenticated { get; set; }
            public int? UserId { get; set; }
            public string UserName { get; set; }
            public bool IsAdmin { get; set; }
        }

        private sealed class CountingStatsStore : IStatsReadStore
        {
            public int CallCount { get; private set; }
            public SiteStatsDto Result { get; set; }

            public Task<SiteStatsDto> GetSiteStatsAsync(CancellationToken cancellationToken)
            {
                CallCount++;
                return Task.FromResult(Result ?? new SiteStatsDto());
            }
        }

        [Fact]
        public void RequireAdmin_NullOrGuestOrRegularUser_ReturnsForbidden()
        {
            Assert.Equal(ErrorType.Forbidden, AdminAuthorization.RequireAdmin(null).Error.Type);
            Assert.Equal(ErrorType.Forbidden, AdminAuthorization.RequireAdmin(new StubCurrentUser()).Error.Type);
            Assert.Equal(ErrorType.Forbidden, AdminAuthorization.RequireAdmin(
                new StubCurrentUser { IsAuthenticated = true, UserId = 2, UserName = "alice", IsAdmin = false }).Error.Type);
            Assert.Equal(ErrorType.Forbidden, AdminAuthorization.RequireAdmin(
                new StubCurrentUser { IsAuthenticated = false, IsAdmin = true }).Error.Type);
        }

        [Fact]
        public void RequireAdmin_AuthenticatedAdmin_ReturnsSuccess()
        {
            Result result = AdminAuthorization.RequireAdmin(
                new StubCurrentUser { IsAuthenticated = true, UserId = 1, UserName = "admin", IsAdmin = true });

            Assert.True(result.IsSuccess);
        }

        [Fact]
        public async Task AdminAccessService_WhenRegularUserCallsDirectly_ReturnsForbiddenWithoutReadingStore()
        {
            var store = new CountingStatsStore();
            var user = new StubCurrentUser { IsAuthenticated = true, UserId = 2, UserName = "alice", IsAdmin = false };
            var service = new AdminAccessService(user, store);

            Result<SiteStatsDto> result = await service.GetOverviewAsync(CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.Forbidden, result.Error.Type);
            Assert.Equal(0, store.CallCount);
        }

        [Fact]
        public async Task AdminAccessService_WhenGuestCallsDirectly_ReturnsForbiddenWithoutReadingStore()
        {
            var store = new CountingStatsStore();
            var service = new AdminAccessService(new StubCurrentUser(), store);

            Result<SiteStatsDto> result = await service.GetOverviewAsync(CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.Forbidden, result.Error.Type);
            Assert.Equal(0, store.CallCount);
        }

        [Fact]
        public async Task AdminAccessService_WhenAdminCalls_ReturnsOverviewStats()
        {
            var expected = new SiteStatsDto { TotalProblems = 26, EasyProblems = 13, MediumProblems = 10, HardProblems = 3 };
            var store = new CountingStatsStore { Result = expected };
            var admin = new StubCurrentUser { IsAuthenticated = true, UserId = 1, UserName = "admin", IsAdmin = true };
            var service = new AdminAccessService(admin, store);

            Result<SiteStatsDto> result = await service.GetOverviewAsync(CancellationToken.None);

            Assert.True(result.IsSuccess);
            Assert.Same(expected, result.Value);
            Assert.Equal(1, store.CallCount);
        }
    }
}
