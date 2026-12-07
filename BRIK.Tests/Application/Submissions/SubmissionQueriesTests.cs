using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Abstractions;
using BRIK.Application.Common;
using BRIK.Application.Submissions;
using BRIK.Domain.Enums;
using Xunit;

namespace BRIK.Tests.Application.Submissions
{
    public class SubmissionQueriesTests
    {
        [Fact]
        public async Task Detail_Owner_ReturnsSubmissionDetail()
        {
            var store = new FakeSubmissionReadStore
            {
                Detail = CreateDetail(id: 10, userId: 7)
            };
            var queries = new SubmissionDetailQueries(new FakeCurrentUser(7), store);

            Result<SubmissionDetailDto> result = await queries.GetByIdAsync(10, CancellationToken.None);

            Assert.True(result.IsSuccess);
            Assert.Equal(10, result.Value.Id);
            Assert.Equal("Two Sum", result.Value.ProblemTitle);
            Assert.Equal("two-sum", result.Value.ProblemSlug);
            Assert.Equal("alice", result.Value.UserName);
        }

        [Fact]
        public async Task Detail_OtherUser_ReturnsNotFound()
        {
            var store = new FakeSubmissionReadStore
            {
                Detail = CreateDetail(id: 10, userId: 7)
            };
            var queries = new SubmissionDetailQueries(new FakeCurrentUser(99), store);

            Result<SubmissionDetailDto> result = await queries.GetByIdAsync(10, CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.NotFound, result.Error.Type);
        }

        [Fact]
        public async Task Detail_AdminUser_CanViewAnotherUsersSubmission()
        {
            var store = new FakeSubmissionReadStore
            {
                Detail = CreateDetail(id: 10, userId: 7)
            };
            var queries = new SubmissionDetailQueries(new FakeCurrentUser(1, isAdmin: true), store);

            Result<SubmissionDetailDto> result = await queries.GetByIdAsync(10, CancellationToken.None);

            Assert.True(result.IsSuccess);
            Assert.Equal(10, result.Value.Id);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-5)]
        public async Task Detail_InvalidId_ReturnsNotFoundWithoutQuerying(int id)
        {
            var store = new FakeSubmissionReadStore
            {
                Detail = CreateDetail(id: 10, userId: 7)
            };
            var queries = new SubmissionDetailQueries(new FakeCurrentUser(7), store);

            Result<SubmissionDetailDto> result = await queries.GetByIdAsync(id, CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.NotFound, result.Error.Type);
            Assert.Equal(0, store.DetailCalls);
        }

        [Fact]
        public async Task Detail_Unauthenticated_ReturnsNotFound()
        {
            var store = new FakeSubmissionReadStore
            {
                Detail = CreateDetail(id: 10, userId: 7)
            };
            var queries = new SubmissionDetailQueries(new FakeCurrentUser(null), store);

            Result<SubmissionDetailDto> result = await queries.GetByIdAsync(10, CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.NotFound, result.Error.Type);
        }

        [Fact]
        public async Task History_AuthenticatedUser_ComputesSummaryAndFiltersByCurrentUser()
        {
            var store = new FakeSubmissionReadStore();
            store.History.Add(CreateItem(1, SubmissionStatus.Completed, Verdict.Accepted));
            store.History.Add(CreateItem(2, SubmissionStatus.Completed, Verdict.WrongAnswer));
            store.History.Add(CreateItem(3, SubmissionStatus.Completed, Verdict.Accepted));
            store.History.Add(CreateItem(4, SubmissionStatus.Pending, null));

            var queries = new SubmissionHistoryQueries(new FakeCurrentUser(42), store);

            Result<SubmissionHistoryDto> result = await queries.GetMineAsync(100, CancellationToken.None);

            Assert.True(result.IsSuccess);
            Assert.Equal(42, store.LastHistoryUserId);
            Assert.Equal(100, store.LastHistoryTake);
            Assert.Equal(4, result.Value.TotalSubmissions);
            Assert.Equal(2, result.Value.AcceptedSubmissions);
            Assert.Equal(50, result.Value.AcceptanceRatePercent);
        }

        [Fact]
        public async Task History_Empty_ReturnsZeroRate()
        {
            var queries = new SubmissionHistoryQueries(new FakeCurrentUser(42), new FakeSubmissionReadStore());

            Result<SubmissionHistoryDto> result = await queries.GetMineAsync(100, CancellationToken.None);

            Assert.True(result.IsSuccess);
            Assert.Empty(result.Value.Items);
            Assert.Equal(0, result.Value.TotalSubmissions);
            Assert.Equal(0, result.Value.AcceptedSubmissions);
            Assert.Equal(0, result.Value.AcceptanceRatePercent);
        }

        [Fact]
        public async Task History_Unauthenticated_ReturnsForbidden()
        {
            var queries = new SubmissionHistoryQueries(new FakeCurrentUser(null), new FakeSubmissionReadStore());

            Result<SubmissionHistoryDto> result = await queries.GetMineAsync(100, CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.Forbidden, result.Error.Type);
        }

        [Theory]
        [InlineData(0, 100)]
        [InlineData(500, 200)]
        public async Task History_ClampsTakeParameter(int requestedTake, int expectedTake)
        {
            var store = new FakeSubmissionReadStore();
            var queries = new SubmissionHistoryQueries(new FakeCurrentUser(42), store);

            Result<SubmissionHistoryDto> result = await queries.GetMineAsync(requestedTake, CancellationToken.None);

            Assert.True(result.IsSuccess);
            Assert.Equal(expectedTake, store.LastHistoryTake);
        }

        private static SubmissionDetailDto CreateDetail(int id, int userId)
        {
            return new SubmissionDetailDto(
                id,
                userId,
                "alice",
                3,
                "Two Sum",
                "two-sum",
                Language.Python,
                SubmissionKind.Submit,
                SubmissionStatus.Completed,
                Verdict.Accepted,
                5,
                5,
                28,
                null,
                null,
                "print(1)",
                new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                new DateTime(2026, 1, 1, 0, 0, 2, DateTimeKind.Utc));
        }

        private static UserSubmissionItemDto CreateItem(int id, SubmissionStatus status, Verdict? verdict)
        {
            return new UserSubmissionItemDto(
                id,
                3,
                "Two Sum",
                "two-sum",
                Language.Cpp,
                SubmissionKind.Submit,
                status,
                verdict,
                verdict == Verdict.Accepted ? 5 : 2,
                5,
                status == SubmissionStatus.Completed ? (int?)15 : null,
                new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc));
        }

        private sealed class FakeCurrentUser : ICurrentUser
        {
            public FakeCurrentUser(int? userId, bool isAdmin = false)
            {
                UserId = userId;
                IsAdmin = isAdmin;
            }

            public bool IsAuthenticated { get { return UserId.HasValue; } }
            public int? UserId { get; private set; }
            public string UserName { get { return UserId.HasValue ? "user" : null; } }
            public bool IsAdmin { get; private set; }
        }

        private sealed class FakeSubmissionReadStore : ISubmissionReadStore
        {
            public SubmissionDetailDto Detail { get; set; }
            public List<UserSubmissionItemDto> History { get; } = new List<UserSubmissionItemDto>();
            public int DetailCalls { get; private set; }
            public int? LastHistoryUserId { get; private set; }
            public int LastHistoryTake { get; private set; }

            public Task<SubmissionDetailDto> GetDetailByIdAsync(int id, bool includeSourceCode, CancellationToken cancellationToken)
            {
                DetailCalls++;
                return Task.FromResult(Detail != null && Detail.Id == id ? Detail : null);
            }

            public Task<RuntimeRankCounts> CountAcceptedRuntimeRankAsync(
                int excludeSubmissionId,
                int problemId,
                Language language,
                int runtimeMs,
                CancellationToken cancellationToken)
            {
                return Task.FromResult(RuntimeRankCounts.Empty);
            }

            public Task<IReadOnlyList<UserSubmissionItemDto>> GetUserSubmissionsAsync(
                int userId,
                int take,
                CancellationToken cancellationToken)
            {
                LastHistoryUserId = userId;
                LastHistoryTake = take;
                return Task.FromResult<IReadOnlyList<UserSubmissionItemDto>>(History);
            }
        }
    }
}
