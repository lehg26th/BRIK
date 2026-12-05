using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Abstractions;
using BRIK.Application.Admin;
using BRIK.Application.Common;
using BRIK.Domain.Entities;
using BRIK.Domain.Enums;
using BRIK.Domain.Interfaces;
using BRIK.Tests.TestUtilities;
using Xunit;

namespace BRIK.Tests.Application.Admin
{
    public sealed class AdminProblemQueriesTests
    {
        [Fact]
        public async Task GetProblemsAsync_WhenNotAdmin_ReturnsForbiddenWithoutCallingStore()
        {
            var store = new StubReadStore();
            var tags = new StubTagRepository();
            var queries = new AdminProblemQueries(RegularUser(), store, tags);

            Result<IReadOnlyList<AdminProblemListItemDto>> result = await queries.GetProblemsAsync(CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.Forbidden, result.Error.Type);
            Assert.Equal(0, store.GetProblemsCalls);
        }

        [Fact]
        public async Task GetProblemsAsync_WhenAdmin_ReturnsAllProblemsFromStore()
        {
            var expected = new List<AdminProblemListItemDto>
            {
                new AdminProblemListItemDto { Id = 1, Title = "Two Sum", Slug = "two-sum", Status = ProblemStatus.Published, SampleTestCount = 2, HiddenTestCount = 3 },
                new AdminProblemListItemDto { Id = 2, Title = "Draft Task", Slug = "draft-task", Status = ProblemStatus.Draft, SampleTestCount = 0, HiddenTestCount = 0 }
            };
            var store = new StubReadStore { ProblemsResult = expected };
            var queries = new AdminProblemQueries(AdminUser(), store, new StubTagRepository());

            Result<IReadOnlyList<AdminProblemListItemDto>> result = await queries.GetProblemsAsync(CancellationToken.None);

            Assert.True(result.IsSuccess);
            Assert.Equal(2, result.Value.Count);
            Assert.Equal(1, store.GetProblemsCalls);
        }

        [Fact]
        public async Task GetForEditAsync_WhenNotAdmin_ReturnsForbiddenWithoutCallingStore()
        {
            var store = new StubReadStore();
            var queries = new AdminProblemQueries(GuestUser(), store, new StubTagRepository());

            Result<AdminProblemEditDto> result = await queries.GetForEditAsync(1, CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.Forbidden, result.Error.Type);
            Assert.Equal(0, store.GetForEditCalls);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-5)]
        public async Task GetForEditAsync_NonPositiveId_ReturnsNotFoundWithoutCallingStore(int invalidId)
        {
            var store = new StubReadStore();
            var queries = new AdminProblemQueries(AdminUser(), store, new StubTagRepository());

            Result<AdminProblemEditDto> result = await queries.GetForEditAsync(invalidId, CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.NotFound, result.Error.Type);
            Assert.Equal(0, store.GetForEditCalls);
        }

        [Fact]
        public async Task GetForEditAsync_MissingProblem_ReturnsNotFound()
        {
            var store = new StubReadStore { EditResult = null };
            var queries = new AdminProblemQueries(AdminUser(), store, new StubTagRepository());

            Result<AdminProblemEditDto> result = await queries.GetForEditAsync(999, CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.NotFound, result.Error.Type);
            Assert.Equal(1, store.GetForEditCalls);
        }

        [Fact]
        public async Task GetForEditAsync_ExistingProblem_ReturnsEditDto()
        {
            var dto = new AdminProblemEditDto
            {
                Id = 3,
                Title = "Two Sum",
                Slug = "two-sum",
                Status = ProblemStatus.Draft,
                SelectedTagIds = new[] { 1, 2 }
            };
            var store = new StubReadStore { EditResult = dto };
            var queries = new AdminProblemQueries(AdminUser(), store, new StubTagRepository());

            Result<AdminProblemEditDto> result = await queries.GetForEditAsync(3, CancellationToken.None);

            Assert.True(result.IsSuccess);
            Assert.Same(dto, result.Value);
        }

        [Fact]
        public async Task GetAvailableTagsAsync_WhenNotAdmin_ReturnsForbiddenWithoutCallingRepo()
        {
            var tags = new StubTagRepository();
            var queries = new AdminProblemQueries(RegularUser(), new StubReadStore(), tags);

            Result<IReadOnlyList<AdminTagOptionDto>> result = await queries.GetAvailableTagsAsync(CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.Forbidden, result.Error.Type);
            Assert.Equal(0, tags.GetAllCalls);
        }

        [Fact]
        public async Task GetAvailableTagsAsync_WhenAdmin_MapsTagsInOrder()
        {
            var tags = new StubTagRepository
            {
                AllTags = new List<Tag>
                {
                    Tag.Create("Array", DomainTestHelper.Now).WithId(1),
                    Tag.Create("Math", DomainTestHelper.Now).WithId(2)
                }
            };
            var queries = new AdminProblemQueries(AdminUser(), new StubReadStore(), tags);

            Result<IReadOnlyList<AdminTagOptionDto>> result = await queries.GetAvailableTagsAsync(CancellationToken.None);

            Assert.True(result.IsSuccess);
            Assert.Equal(2, result.Value.Count);
            Assert.Equal(1, result.Value[0].Id);
            Assert.Equal("Array", result.Value[0].Name);
            Assert.Equal(2, result.Value[1].Id);
            Assert.Equal("Math", result.Value[1].Name);
        }

        private static ICurrentUser AdminUser()
        {
            return new StubCurrentUser { IsAuthenticated = true, UserId = 1, UserName = "admin", IsAdmin = true };
        }

        private static ICurrentUser RegularUser()
        {
            return new StubCurrentUser { IsAuthenticated = true, UserId = 2, UserName = "alice", IsAdmin = false };
        }

        private static ICurrentUser GuestUser()
        {
            return new StubCurrentUser();
        }

        private sealed class StubCurrentUser : ICurrentUser
        {
            public bool IsAuthenticated { get; set; }
            public int? UserId { get; set; }
            public string UserName { get; set; }
            public bool IsAdmin { get; set; }
        }

        private sealed class StubReadStore : IAdminProblemReadStore
        {
            public int GetProblemsCalls { get; private set; }
            public int GetForEditCalls { get; private set; }
            public IReadOnlyList<AdminProblemListItemDto> ProblemsResult { get; set; } = new List<AdminProblemListItemDto>();
            public AdminProblemEditDto EditResult { get; set; }

            public Task<IReadOnlyList<AdminProblemListItemDto>> GetProblemsAsync(CancellationToken cancellationToken)
            {
                GetProblemsCalls++;
                return Task.FromResult(ProblemsResult);
            }

            public Task<AdminProblemEditDto> GetForEditAsync(int id, CancellationToken cancellationToken)
            {
                GetForEditCalls++;
                return Task.FromResult(EditResult);
            }
        }

        private sealed class StubTagRepository : ITagRepository
        {
            public int GetAllCalls { get; private set; }
            public IReadOnlyList<Tag> AllTags { get; set; } = new List<Tag>();

            public Task<IReadOnlyList<Tag>> GetAllAsync(CancellationToken cancellationToken)
            {
                GetAllCalls++;
                return Task.FromResult(AllTags);
            }

            public Task<Tag> GetByIdAsync(int id, CancellationToken cancellationToken) { throw new System.NotImplementedException(); }
            public Task<IReadOnlyList<Tag>> GetByIdsAsync(IEnumerable<int> ids, CancellationToken cancellationToken) { throw new System.NotImplementedException(); }
            public Task<bool> ExistsByNameAsync(string name, int? excludeTagId, CancellationToken cancellationToken) { throw new System.NotImplementedException(); }
            public void Add(Tag tag) { throw new System.NotImplementedException(); }
            public void Remove(Tag tag) { throw new System.NotImplementedException(); }
        }
    }
}
