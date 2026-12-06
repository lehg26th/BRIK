using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Abstractions;
using BRIK.Application.Admin;
using BRIK.Application.Common;
using BRIK.Tests.TestUtilities;
using Xunit;

namespace BRIK.Tests.Application.Admin
{
    public sealed class AdminTagQueriesTests
    {
        [Fact]
        public async Task GetTagsAsync_WhenRegularUser_ReturnsForbiddenWithoutCallingStore()
        {
            var store = new StubReadStore();
            var queries = new AdminTagQueries(RegularUser(), store);

            Result<IReadOnlyList<AdminTagListItemDto>> result = await queries.GetTagsAsync(CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.Forbidden, result.Error.Type);
            Assert.Equal(0, store.CallCount);
        }

        [Fact]
        public async Task GetTagsAsync_WhenGuest_ReturnsForbiddenWithoutCallingStore()
        {
            var store = new StubReadStore();
            var queries = new AdminTagQueries(GuestUser(), store);

            Result<IReadOnlyList<AdminTagListItemDto>> result = await queries.GetTagsAsync(CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.Forbidden, result.Error.Type);
            Assert.Equal(0, store.CallCount);
        }

        [Fact]
        public async Task GetTagsAsync_WhenUnauthenticatedEvenWithIsAdminTrue_ReturnsForbiddenWithoutCallingStore()
        {
            var store = new StubReadStore();
            var unauthenticatedAdmin = new StubCurrentUser(false, 1, "admin", true);
            var queries = new AdminTagQueries(unauthenticatedAdmin, store);

            Result<IReadOnlyList<AdminTagListItemDto>> result = await queries.GetTagsAsync(CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.Forbidden, result.Error.Type);
            Assert.Equal(0, store.CallCount);
        }

        [Fact]
        public async Task GetTagsAsync_WhenAdmin_ReturnsTagsFromStore()
        {
            var expected = new List<AdminTagListItemDto>
            {
                new AdminTagListItemDto { Id = 1, Name = "Array", ProblemCount = 4, CreatedAt = DomainTestHelper.Now },
                new AdminTagListItemDto { Id = 2, Name = "Graph", ProblemCount = 0, CreatedAt = DomainTestHelper.Now.AddHours(1) }
            }.AsReadOnly();
            var store = new StubReadStore { TagsResult = expected };
            var queries = new AdminTagQueries(AdminUser(), store);

            Result<IReadOnlyList<AdminTagListItemDto>> result = await queries.GetTagsAsync(CancellationToken.None);

            Assert.True(result.IsSuccess);
            Assert.Same(expected, result.Value);
            Assert.Equal(2, result.Value.Count);
            Assert.Equal(1, store.CallCount);
        }

        [Fact]
        public async Task GetTagsAsync_WhenAdminAndStoreEmpty_ReturnsEmptySuccessList()
        {
            var store = new StubReadStore { TagsResult = Array.Empty<AdminTagListItemDto>() };
            var queries = new AdminTagQueries(AdminUser(), store);

            Result<IReadOnlyList<AdminTagListItemDto>> result = await queries.GetTagsAsync(CancellationToken.None);

            Assert.True(result.IsSuccess);
            Assert.Empty(result.Value);
            Assert.Equal(1, store.CallCount);
        }

        private static ICurrentUser AdminUser() { return new StubCurrentUser(true, 1, "admin", true); }
        private static ICurrentUser RegularUser() { return new StubCurrentUser(true, 2, "alice", false); }
        private static ICurrentUser GuestUser() { return new StubCurrentUser(false, null, null, false); }

        private sealed class StubReadStore : IAdminTagReadStore
        {
            public int CallCount { get; private set; }
            public IReadOnlyList<AdminTagListItemDto> TagsResult { get; set; } = Array.Empty<AdminTagListItemDto>();

            public Task<IReadOnlyList<AdminTagListItemDto>> GetTagsAsync(CancellationToken cancellationToken)
            {
                CallCount++;
                return Task.FromResult(TagsResult);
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
