using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Abstractions;
using BRIK.Application.Admin;
using BRIK.Application.Common;
using BRIK.Domain.Enums;
using BRIK.Tests.TestUtilities;
using Xunit;

namespace BRIK.Tests.Application.Admin
{
    public sealed class AdminUserQueriesTests
    {
        [Fact]
        public async Task GetUsersAsync_WhenRegularUser_ReturnsForbiddenWithoutCallingStore()
        {
            var store = new StubReadStore();
            var queries = new AdminUserQueries(RegularUser(), store);

            Result<IReadOnlyList<AdminUserListItemDto>> result = await queries.GetUsersAsync(CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.Forbidden, result.Error.Type);
            Assert.Equal(0, store.CallCount);
        }

        [Fact]
        public async Task GetUsersAsync_WhenGuest_ReturnsForbiddenWithoutCallingStore()
        {
            var store = new StubReadStore();
            var queries = new AdminUserQueries(GuestUser(), store);

            Result<IReadOnlyList<AdminUserListItemDto>> result = await queries.GetUsersAsync(CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.Forbidden, result.Error.Type);
            Assert.Equal(0, store.CallCount);
        }

        [Fact]
        public async Task GetUsersAsync_WhenUnauthenticatedEvenWithIsAdminTrue_ReturnsForbiddenWithoutCallingStore()
        {
            var store = new StubReadStore();
            var unauthenticatedAdmin = new StubCurrentUser(false, 1, "admin", true);
            var queries = new AdminUserQueries(unauthenticatedAdmin, store);

            Result<IReadOnlyList<AdminUserListItemDto>> result = await queries.GetUsersAsync(CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.Forbidden, result.Error.Type);
            Assert.Equal(0, store.CallCount);
        }

        [Fact]
        public async Task GetUsersAsync_WhenAdmin_ReturnsUsersFromStore()
        {
            var expected = new List<AdminUserListItemDto>
            {
                new AdminUserListItemDto
                {
                    Id = 1,
                    UserName = "admin",
                    Email = "admin@example.com",
                    Role = Role.Admin,
                    IsLocked = false,
                    IsTemporarilyLocked = false,
                    SolvedCount = 5,
                    SubmissionCount = 8,
                    CreatedAt = DomainTestHelper.Now
                },
                new AdminUserListItemDto
                {
                    Id = 2,
                    UserName = "alice",
                    Email = "alice@example.com",
                    Role = Role.User,
                    IsLocked = true,
                    IsTemporarilyLocked = true,
                    SolvedCount = 2,
                    SubmissionCount = 4,
                    CreatedAt = DomainTestHelper.Now.AddDays(1)
                }
            }.AsReadOnly();
            var store = new StubReadStore { UsersResult = expected };
            var queries = new AdminUserQueries(AdminUser(), store);

            Result<IReadOnlyList<AdminUserListItemDto>> result = await queries.GetUsersAsync(CancellationToken.None);

            Assert.True(result.IsSuccess);
            Assert.Same(expected, result.Value);
            Assert.Equal(2, result.Value.Count);
            Assert.Equal(1, store.CallCount);
        }

        [Fact]
        public async Task GetUsersAsync_WhenAdminAndStoreEmpty_ReturnsEmptySuccessList()
        {
            var store = new StubReadStore { UsersResult = Array.Empty<AdminUserListItemDto>() };
            var queries = new AdminUserQueries(AdminUser(), store);

            Result<IReadOnlyList<AdminUserListItemDto>> result = await queries.GetUsersAsync(CancellationToken.None);

            Assert.True(result.IsSuccess);
            Assert.Empty(result.Value);
            Assert.Equal(1, store.CallCount);
        }

        private static ICurrentUser AdminUser() { return new StubCurrentUser(true, 1, "admin", true); }
        private static ICurrentUser RegularUser() { return new StubCurrentUser(true, 2, "alice", false); }
        private static ICurrentUser GuestUser() { return new StubCurrentUser(false, null, null, false); }

        private sealed class StubReadStore : IAdminUserReadStore
        {
            public int CallCount { get; private set; }
            public IReadOnlyList<AdminUserListItemDto> UsersResult { get; set; } = Array.Empty<AdminUserListItemDto>();

            public Task<IReadOnlyList<AdminUserListItemDto>> GetUsersAsync(CancellationToken cancellationToken)
            {
                CallCount++;
                return Task.FromResult(UsersResult);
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
