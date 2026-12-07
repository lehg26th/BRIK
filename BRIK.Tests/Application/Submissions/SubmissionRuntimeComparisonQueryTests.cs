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
    public class SubmissionRuntimeComparisonQueryTests
    {
        [Fact]
        public async Task Detail_Eligible_CallsCountWithExactParameters()
        {
            var store = new Store { Detail = Detail(id: 10, userId: 7, problemId: 3, language: Language.Python, runtimeMs: 110), Counts = new RuntimeRankCounts(3, 4) };
            var queries = new SubmissionDetailQueries(new User(7), store);

            Result<SubmissionDetailDto> result = await queries.GetByIdAsync(10, CancellationToken.None);

            Assert.True(result.IsSuccess);
            Assert.Equal(1, store.CountCalls);
            Assert.Equal(10, store.LastExcludeId);
            Assert.Equal(3, store.LastProblemId);
            Assert.Equal(Language.Python, store.LastLanguage);
            Assert.Equal(110, store.LastRuntimeMs);
        }

        [Fact]
        public async Task Detail_Eligible_AC1_Returns75Percent()
        {
            var store = new Store { Detail = Detail(10, 7), Counts = new RuntimeRankCounts(3, 4) };
            var queries = new SubmissionDetailQueries(new User(7), store);

            Result<SubmissionDetailDto> result = await queries.GetByIdAsync(10, CancellationToken.None);

            Assert.NotNull(result.Value.RuntimeComparison);
            Assert.Equal(75.0, result.Value.RuntimeComparison.FasterThanPercent);
            Assert.Equal(4, result.Value.RuntimeComparison.OthersCount);
            Assert.False(result.Value.RuntimeComparison.IsFirstAcceptedInLanguage);
        }

        [Fact]
        public async Task Detail_Eligible_AC3_Returns25Percent()
        {
            var store = new Store { Detail = Detail(10, 7), Counts = new RuntimeRankCounts(1, 4) };
            var queries = new SubmissionDetailQueries(new User(7), store);

            Result<SubmissionDetailDto> result = await queries.GetByIdAsync(10, CancellationToken.None);

            Assert.Equal(25.0, result.Value.RuntimeComparison.FasterThanPercent);
        }

        [Fact]
        public async Task Detail_Eligible_AC4_NoOthers_IsFirstAcceptedWithNullPercent()
        {
            var store = new Store { Detail = Detail(10, 7), Counts = RuntimeRankCounts.Empty };
            var queries = new SubmissionDetailQueries(new User(7), store);

            Result<SubmissionDetailDto> result = await queries.GetByIdAsync(10, CancellationToken.None);

            Assert.NotNull(result.Value.RuntimeComparison);
            Assert.True(result.Value.RuntimeComparison.IsFirstAcceptedInLanguage);
            Assert.Null(result.Value.RuntimeComparison.FasterThanPercent);
        }

        [Fact]
        public async Task Detail_Eligible_StoreReturnsNullCounts_TreatedAsEmpty()
        {
            var store = new Store { Detail = Detail(10, 7), Counts = null };
            var queries = new SubmissionDetailQueries(new User(7), store);

            Result<SubmissionDetailDto> result = await queries.GetByIdAsync(10, CancellationToken.None);

            Assert.True(result.Value.RuntimeComparison.IsFirstAcceptedInLanguage);
        }

        [Fact]
        public async Task Detail_AdminViewingOthersEligibleSubmission_CallsCount()
        {
            var store = new Store { Detail = Detail(10, 7), Counts = new RuntimeRankCounts(1, 2) };
            var queries = new SubmissionDetailQueries(new User(1, isAdmin: true), store);

            Result<SubmissionDetailDto> result = await queries.GetByIdAsync(10, CancellationToken.None);

            Assert.True(result.IsSuccess);
            Assert.Equal(1, store.CountCalls);
            Assert.Equal(50.0, result.Value.RuntimeComparison.FasterThanPercent);
        }

        [Fact]
        public async Task Detail_NotOwnerNotAdmin_NotFoundAndNoCount()
        {
            var store = new Store { Detail = Detail(10, 7), Counts = new RuntimeRankCounts(1, 2) };
            var queries = new SubmissionDetailQueries(new User(99), store);

            Result<SubmissionDetailDto> result = await queries.GetByIdAsync(10, CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.NotFound, result.Error.Type);
            Assert.Equal(0, store.CountCalls);
        }

        [Fact]
        public async Task Detail_Unauthenticated_NoCount()
        {
            var store = new Store { Detail = Detail(10, 7) };
            var queries = new SubmissionDetailQueries(new User(null), store);

            Result<SubmissionDetailDto> result = await queries.GetByIdAsync(10, CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(0, store.CountCalls);
        }

        [Fact]
        public async Task Detail_UnknownSubmission_NoCount()
        {
            var store = new Store { Detail = null };
            var queries = new SubmissionDetailQueries(new User(7), store);

            Result<SubmissionDetailDto> result = await queries.GetByIdAsync(10, CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(0, store.CountCalls);
        }

        [Fact]
        public async Task Detail_RunKind_NotEligible_NoCountAndNoComparison()
        {
            var store = new Store { Detail = Detail(10, 7, kind: SubmissionKind.Run) };
            var queries = new SubmissionDetailQueries(new User(7), store);

            Result<SubmissionDetailDto> result = await queries.GetByIdAsync(10, CancellationToken.None);

            Assert.True(result.IsSuccess);
            Assert.Null(result.Value.RuntimeComparison);
            Assert.Equal(0, store.CountCalls);
        }

        [Theory]
        [InlineData(SubmissionStatus.Pending)]
        [InlineData(SubmissionStatus.Running)]
        public async Task Detail_NotCompleted_NotEligible_NoCount(SubmissionStatus status)
        {
            var store = new Store { Detail = Detail(10, 7, status: status, verdict: null, runtimeMs: null) };
            var queries = new SubmissionDetailQueries(new User(7), store);

            Result<SubmissionDetailDto> result = await queries.GetByIdAsync(10, CancellationToken.None);

            Assert.Null(result.Value.RuntimeComparison);
            Assert.Equal(0, store.CountCalls);
        }

        [Fact]
        public async Task Detail_WrongAnswer_NotEligible_NoCount()
        {
            var store = new Store { Detail = Detail(10, 7, verdict: Verdict.WrongAnswer) };
            var queries = new SubmissionDetailQueries(new User(7), store);

            Result<SubmissionDetailDto> result = await queries.GetByIdAsync(10, CancellationToken.None);

            Assert.Null(result.Value.RuntimeComparison);
            Assert.Equal(0, store.CountCalls);
        }

        [Fact]
        public async Task Detail_NullRuntime_NotEligible_NoCount()
        {
            var store = new Store { Detail = Detail(10, 7, runtimeMs: null) };
            var queries = new SubmissionDetailQueries(new User(7), store);

            Result<SubmissionDetailDto> result = await queries.GetByIdAsync(10, CancellationToken.None);

            Assert.Null(result.Value.RuntimeComparison);
            Assert.Equal(0, store.CountCalls);
        }

        [Fact]
        public async Task Detail_DefaultOverload_IncludesSourceCode()
        {
            var store = new Store { Detail = Detail(10, 7) };
            var queries = new SubmissionDetailQueries(new User(7), store);

            await queries.GetByIdAsync(10, CancellationToken.None);

            Assert.True(store.LastIncludeSourceCode);
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public async Task Detail_IncludeSourceCodeFlag_IsForwardedToStore(bool include)
        {
            var store = new Store { Detail = Detail(10, 7) };
            var queries = new SubmissionDetailQueries(new User(7), store);

            await queries.GetByIdAsync(10, include, CancellationToken.None);

            Assert.Equal(include, store.LastIncludeSourceCode);
        }

        [Fact]
        public async Task Detail_WithoutSourceCode_StillComputesComparison()
        {
            var store = new Store { Detail = Detail(10, 7), Counts = new RuntimeRankCounts(3, 4) };
            var queries = new SubmissionDetailQueries(new User(7), store);

            Result<SubmissionDetailDto> result = await queries.GetByIdAsync(10, false, CancellationToken.None);

            Assert.Equal(75.0, result.Value.RuntimeComparison.FasterThanPercent);
        }

        private static SubmissionDetailDto Detail(
            int id,
            int userId,
            int problemId = 3,
            Language language = Language.Python,
            SubmissionKind kind = SubmissionKind.Submit,
            SubmissionStatus status = SubmissionStatus.Completed,
            Verdict? verdict = Verdict.Accepted,
            int? runtimeMs = 110)
        {
            return new SubmissionDetailDto(
                id, userId, "alice", problemId, "Two Sum", "two-sum", language, kind, status, verdict,
                5, 5, runtimeMs, null, null, "print(1)",
                new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                new DateTime(2026, 1, 1, 0, 0, 2, DateTimeKind.Utc));
        }

        private sealed class User : ICurrentUser
        {
            public User(int? userId, bool isAdmin = false)
            {
                UserId = userId;
                IsAdmin = isAdmin;
            }

            public bool IsAuthenticated { get { return UserId.HasValue; } }
            public int? UserId { get; private set; }
            public string UserName { get { return UserId.HasValue ? "user" : null; } }
            public bool IsAdmin { get; private set; }
        }

        private sealed class Store : ISubmissionReadStore
        {
            public SubmissionDetailDto Detail { get; set; }
            public RuntimeRankCounts Counts { get; set; }
            public int CountCalls { get; private set; }
            public int LastExcludeId { get; private set; }
            public int LastProblemId { get; private set; }
            public Language LastLanguage { get; private set; }
            public int LastRuntimeMs { get; private set; }
            public bool LastIncludeSourceCode { get; private set; }

            public Task<SubmissionDetailDto> GetDetailByIdAsync(int id, bool includeSourceCode, CancellationToken cancellationToken)
            {
                LastIncludeSourceCode = includeSourceCode;
                return Task.FromResult(Detail != null && Detail.Id == id ? Detail : null);
            }

            public Task<RuntimeRankCounts> CountAcceptedRuntimeRankAsync(
                int excludeSubmissionId, int problemId, Language language, int runtimeMs, CancellationToken cancellationToken)
            {
                CountCalls++;
                LastExcludeId = excludeSubmissionId;
                LastProblemId = problemId;
                LastLanguage = language;
                LastRuntimeMs = runtimeMs;
                return Task.FromResult(Counts);
            }

            public Task<IReadOnlyList<UserSubmissionItemDto>> GetUserSubmissionsAsync(int userId, int take, CancellationToken cancellationToken)
            {
                return Task.FromResult<IReadOnlyList<UserSubmissionItemDto>>(new List<UserSubmissionItemDto>());
            }
        }
    }
}
