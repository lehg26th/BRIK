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
    public sealed class AdminSubmissionQueriesTests
    {
        [Fact]
        public void Constructor_NullCurrentUser_ThrowsArgumentNullException()
        {
            var store = new StubReadStore();

            ArgumentNullException ex = Assert.Throws<ArgumentNullException>(
                () => new AdminSubmissionQueries(null, store));

            Assert.Equal("currentUser", ex.ParamName);
        }

        [Fact]
        public void Constructor_NullReadStore_ThrowsArgumentNullException()
        {
            ArgumentNullException ex = Assert.Throws<ArgumentNullException>(
                () => new AdminSubmissionQueries(AdminUser(), null));

            Assert.Equal("readStore", ex.ParamName);
        }

        [Fact]
        public async Task GetSubmissionsAsync_WhenRegularUser_ReturnsForbiddenWithoutCallingStore()
        {
            var store = new StubReadStore();
            var queries = new AdminSubmissionQueries(RegularUser(), store);

            Result<IReadOnlyList<AdminSubmissionListItemDto>> result =
                await queries.GetSubmissionsAsync(AdminSubmissionQueries.DefaultTake, CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.Forbidden, result.Error.Type);
            Assert.Equal(0, store.CallCount);
        }

        [Fact]
        public async Task GetSubmissionsAsync_WhenGuest_ReturnsForbiddenWithoutCallingStore()
        {
            var store = new StubReadStore();
            var queries = new AdminSubmissionQueries(GuestUser(), store);

            Result<IReadOnlyList<AdminSubmissionListItemDto>> result =
                await queries.GetSubmissionsAsync(AdminSubmissionQueries.DefaultTake, CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.Forbidden, result.Error.Type);
            Assert.Equal(0, store.CallCount);
        }

        [Fact]
        public async Task GetSubmissionsAsync_WhenUnauthenticatedEvenWithIsAdminTrue_ReturnsForbiddenWithoutCallingStore()
        {
            var store = new StubReadStore();
            var unauthenticatedAdmin = new StubCurrentUser(false, 1, "admin", true);
            var queries = new AdminSubmissionQueries(unauthenticatedAdmin, store);

            Result<IReadOnlyList<AdminSubmissionListItemDto>> result =
                await queries.GetSubmissionsAsync(AdminSubmissionQueries.DefaultTake, CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.Forbidden, result.Error.Type);
            Assert.Equal(0, store.CallCount);
        }

        [Theory]
        [InlineData(0, 500)]
        [InlineData(-10, 500)]
        [InlineData(1, 1)]
        [InlineData(200, 200)]
        [InlineData(1000, 1000)]
        [InlineData(5000, 1000)]
        public async Task GetSubmissionsAsync_WhenAdmin_ClampsTakeParameter(int requestedTake, int expectedTake)
        {
            var store = new StubReadStore();
            var queries = new AdminSubmissionQueries(AdminUser(), store);

            Result<IReadOnlyList<AdminSubmissionListItemDto>> result =
                await queries.GetSubmissionsAsync(requestedTake, CancellationToken.None);

            Assert.True(result.IsSuccess);
            Assert.Equal(1, store.CallCount);
            Assert.Equal(expectedTake, store.LastTake);
        }

        [Fact]
        public async Task GetSubmissionsAsync_WhenAdmin_ReturnsListAndForwardsCancellationToken()
        {
            var expected = new List<AdminSubmissionListItemDto>
            {
                new AdminSubmissionListItemDto
                {
                    Id = 42,
                    UserId = 2,
                    UserName = "alice",
                    ProblemId = 7,
                    ProblemTitle = "Two Sum",
                    ProblemSlug = "two-sum",
                    Language = Language.CSharp,
                    Kind = SubmissionKind.Submit,
                    Status = SubmissionStatus.Completed,
                    Verdict = Verdict.Accepted,
                    PassedTests = 5,
                    TotalTests = 5,
                    RuntimeMs = 12,
                    CreatedAt = DomainTestHelper.Now
                }
            }.AsReadOnly();
            var store = new StubReadStore { ItemsResult = expected };
            var queries = new AdminSubmissionQueries(AdminUser(), store);

            using (var cts = new CancellationTokenSource())
            {
                Result<IReadOnlyList<AdminSubmissionListItemDto>> result =
                    await queries.GetSubmissionsAsync(250, cts.Token);

                Assert.True(result.IsSuccess);
                Assert.Same(expected, result.Value);
                Assert.Equal(1, store.CallCount);
                Assert.Equal(250, store.LastTake);
                Assert.Equal(cts.Token, store.LastCancellationToken);
            }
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

        private sealed class StubReadStore : IAdminSubmissionReadStore
        {
            public int CallCount { get; private set; }
            public int LastTake { get; private set; }
            public CancellationToken LastCancellationToken { get; private set; }
            public IReadOnlyList<AdminSubmissionListItemDto> ItemsResult { get; set; } =
                Array.Empty<AdminSubmissionListItemDto>();

            public Task<IReadOnlyList<AdminSubmissionListItemDto>> GetSubmissionsAsync(
                int take,
                CancellationToken cancellationToken)
            {
                CallCount++;
                LastTake = take;
                LastCancellationToken = cancellationToken;
                return Task.FromResult(ItemsResult);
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
