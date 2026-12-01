using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Abstractions;
using BRIK.Application.Common;
using BRIK.Application.Problems;
using BRIK.Domain.Enums;
using Xunit;

namespace BRIK.Tests.Application.Problems
{
    public class ProblemQueriesTests
    {
        private sealed class FakeCurrentUser : ICurrentUser
        {
            public bool IsAuthenticated { get; set; }
            public int? UserId { get; set; }
            public string UserName { get; set; }
            public bool IsAdmin { get; set; }
        }

        private sealed class SpyProblemReadStore : IProblemReadStore
        {
            public ProblemFilter LastFilter { get; private set; }
            public int LastSkip { get; private set; }
            public int LastTake { get; private set; }
            public int? LastUserId { get; private set; }
            public string LastSlug { get; private set; }
            public bool LastIncludeUnpublished { get; private set; }
            public int GetDetailCallCount { get; private set; }

            public PagedResult<ProblemListItemDto> SearchResult { get; set; }
            public ProblemDetailDto DetailResult { get; set; }

            public SpyProblemReadStore()
            {
                SearchResult = new PagedResult<ProblemListItemDto>(Array.Empty<ProblemListItemDto>(), 0);
            }

            public PagedResult<ProblemListItemDto> Search(ProblemFilter filter, int skip, int take, int? userId)
            {
                LastFilter = filter;
                LastSkip = skip;
                LastTake = take;
                LastUserId = userId;
                return SearchResult;
            }

            public Task<PagedResult<ProblemListItemDto>> SearchAsync(
                ProblemFilter filter, int skip, int take, int? userId, CancellationToken cancellationToken)
            {
                LastFilter = filter;
                LastSkip = skip;
                LastTake = take;
                LastUserId = userId;
                return Task.FromResult(SearchResult);
            }

            public Task<ProblemDetailDto> GetDetailBySlugAsync(
                string slug, bool includeUnpublished, CancellationToken cancellationToken)
            {
                GetDetailCallCount++;
                LastSlug = slug;
                LastIncludeUnpublished = includeUnpublished;
                return Task.FromResult(DetailResult);
            }
        }

        [Fact]
        public void PagedResult_InvalidArgs_Throw()
        {
            Assert.Throws<ArgumentNullException>(() => new PagedResult<string>(null, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new PagedResult<string>(Array.Empty<string>(), -1));
        }

        [Theory]
        [InlineData("Easy", Difficulty.Easy)]
        [InlineData("medium", Difficulty.Medium)]
        [InlineData(" HARD ", Difficulty.Hard)]
        public void ProblemFilter_ParseDifficulty_ValidValues_ReturnEnum(string raw, Difficulty expected)
        {
            Assert.Equal(expected, ProblemFilter.ParseDifficulty(raw));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData("Abc")]
        [InlineData("0")]
        [InlineData("99")]
        public void ProblemFilter_ParseDifficulty_InvalidValues_ReturnNull(string raw)
        {
            Assert.Null(ProblemFilter.ParseDifficulty(raw));
        }

        [Fact]
        public void ProblemFilter_NormalizesBlankTagAndSearchToNull()
        {
            var filter = new ProblemFilter(Difficulty.Easy, "  Array  ", "   ");

            Assert.Equal(Difficulty.Easy, filter.Difficulty);
            Assert.Equal("Array", filter.Tag);
            Assert.Null(filter.Search);
        }

        [Fact]
        public void Search_ClampsTakeToMaxPageSize_AndNormalizesNegativeSkip()
        {
            var store = new SpyProblemReadStore();
            var user = new FakeCurrentUser { IsAuthenticated = false };
            var queries = new ProblemQueries(store, user);

            queries.Search(null, -15, 1000);

            Assert.NotNull(store.LastFilter);
            Assert.Equal(0, store.LastSkip);
            Assert.Equal(ProblemQueries.MaxPageSize, store.LastTake);
            Assert.Null(store.LastUserId);
        }

        [Fact]
        public async Task SearchAsync_ClampsZeroOrNegativeTakeToOne_AndPassesAuthenticatedUserId()
        {
            var store = new SpyProblemReadStore();
            var user = new FakeCurrentUser { IsAuthenticated = true, UserId = 42, UserName = "alice" };
            var queries = new ProblemQueries(store, user);
            var filter = new ProblemFilter(Difficulty.Medium, "Array", "sum");

            await queries.SearchAsync(filter, 20, 0, CancellationToken.None);

            Assert.Same(filter, store.LastFilter);
            Assert.Equal(20, store.LastSkip);
            Assert.Equal(1, store.LastTake);
            Assert.Equal(42, store.LastUserId);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData("two--sum")]
        [InlineData("invalid_slug!")]
        public async Task GetBySlugAsync_InvalidSlug_ReturnsNotFoundWithoutCallingStore(string rawSlug)
        {
            var store = new SpyProblemReadStore();
            var user = new FakeCurrentUser { IsAuthenticated = true, UserId = 1, IsAdmin = true };
            var queries = new ProblemQueries(store, user);

            var result = await queries.GetBySlugAsync(rawSlug, CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.NotFound, result.Error.Type);
            Assert.Equal("Problem.NotFound", result.Error.Code);
            Assert.Equal(0, store.GetDetailCallCount);
        }

        [Fact]
        public async Task GetBySlugAsync_NormalizesSlug_AndExcludesUnpublishedForNonAdmin()
        {
            var store = new SpyProblemReadStore { DetailResult = null };
            var user = new FakeCurrentUser { IsAuthenticated = true, UserId = 7, IsAdmin = false };
            var queries = new ProblemQueries(store, user);

            var result = await queries.GetBySlugAsync("  Two-Sum  ", CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.NotFound, result.Error.Type);
            Assert.Equal("two-sum", store.LastSlug);
            Assert.False(store.LastIncludeUnpublished);
        }

        [Fact]
        public async Task GetBySlugAsync_Admin_RequestsIncludeUnpublished_AndReturnsDto()
        {
            var expected = new ProblemDetailDto
            {
                Id = 10,
                Title = "Two Sum",
                Slug = "two-sum",
                Difficulty = Difficulty.Easy,
                Status = ProblemStatus.Draft,
                Tags = new[] { "Array" },
                SampleTests = new[]
                {
                    new SampleTestDto { Order = 1, Input = "[2,7]\n9", ExpectedOutput = "[0,1]" }
                }
            };
            var store = new SpyProblemReadStore { DetailResult = expected };
            var user = new FakeCurrentUser { IsAuthenticated = true, UserId = 1, IsAdmin = true };
            var queries = new ProblemQueries(store, user);

            var result = await queries.GetBySlugAsync("two-sum", CancellationToken.None);

            Assert.True(result.IsSuccess);
            Assert.True(store.LastIncludeUnpublished);
            Assert.Same(expected, result.Value);
        }

        [Fact]
        public void ProblemDetailDto_And_SampleTestDto_ExposeNoHiddenTestMembers()
        {
            var detailProps = typeof(ProblemDetailDto).GetProperties().Select(p => p.Name).ToArray();
            var sampleProps = typeof(SampleTestDto).GetProperties().Select(p => p.Name).ToArray();

            Assert.DoesNotContain("TestCases", detailProps);
            Assert.DoesNotContain("TestCaseSet", detailProps);
            Assert.DoesNotContain("IsHidden", sampleProps);
        }
    }
}
