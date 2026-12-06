using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Abstractions;
using BRIK.Application.Admin;
using BRIK.Application.Common;
using BRIK.Domain.Enums;
using Xunit;

namespace BRIK.Tests.Application.Admin
{
    public sealed class AdminTestCaseQueriesTests
    {
        [Fact]
        public async Task GetByProblemIdAsync_WhenNotAdmin_ReturnsForbiddenWithoutCallingStore()
        {
            var store = new StubReadStore();
            var queries = new AdminTestCaseQueries(RegularUser(), store);

            Result<AdminProblemTestCasesDto> result = await queries.GetByProblemIdAsync(1, CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.Forbidden, result.Error.Type);
            Assert.Equal(0, store.Calls);
        }

        [Fact]
        public async Task GetByProblemIdAsync_WhenGuest_ReturnsForbiddenWithoutCallingStore()
        {
            var store = new StubReadStore();
            var queries = new AdminTestCaseQueries(GuestUser(), store);

            Result<AdminProblemTestCasesDto> result = await queries.GetByProblemIdAsync(1, CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.Forbidden, result.Error.Type);
            Assert.Equal(0, store.Calls);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-4)]
        public async Task GetByProblemIdAsync_NonPositiveProblemId_ReturnsNotFoundWithoutCallingStore(int invalidId)
        {
            var store = new StubReadStore();
            var queries = new AdminTestCaseQueries(AdminUser(), store);

            Result<AdminProblemTestCasesDto> result = await queries.GetByProblemIdAsync(invalidId, CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.NotFound, result.Error.Type);
            Assert.Equal(0, store.Calls);
        }

        [Fact]
        public async Task GetByProblemIdAsync_MissingProblem_ReturnsNotFound()
        {
            var store = new StubReadStore { Result = null };
            var queries = new AdminTestCaseQueries(AdminUser(), store);

            Result<AdminProblemTestCasesDto> result = await queries.GetByProblemIdAsync(999, CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.NotFound, result.Error.Type);
            Assert.Equal(1, store.Calls);
        }

        [Fact]
        public async Task GetByProblemIdAsync_WhenAdminAndProblemExists_ReturnsDtoFromStore()
        {
            var expected = new AdminProblemTestCasesDto
            {
                ProblemId = 7,
                ProblemTitle = "Two Sum",
                ProblemSlug = "two-sum",
                ProblemStatus = ProblemStatus.Published,
                FunctionSignature = "{\"name\":\"twoSum\",\"params\":[{\"name\":\"nums\",\"type\":\"int[]\"}],\"returns\":\"int[]\"}",
                SampleCount = 1,
                HiddenCount = 1,
                TestCases = new List<AdminTestCaseItemDto>
                {
                    new AdminTestCaseItemDto { Id = 10, Order = 1, Input = "[1,2]", ExpectedOutput = "[0,1]", IsHidden = false },
                    new AdminTestCaseItemDto { Id = 11, Order = 2, Input = "[3,4]", ExpectedOutput = "[0,1]", IsHidden = true }
                }.AsReadOnly()
            };
            var store = new StubReadStore { Result = expected };
            var queries = new AdminTestCaseQueries(AdminUser(), store);

            Result<AdminProblemTestCasesDto> result = await queries.GetByProblemIdAsync(7, CancellationToken.None);

            Assert.True(result.IsSuccess);
            Assert.Same(expected, result.Value);
            Assert.Equal(1, store.Calls);
            Assert.Equal(7, store.LastProblemId);
        }

        private static ICurrentUser AdminUser() { return new StubCurrentUser(true, 1, "admin", true); }
        private static ICurrentUser RegularUser() { return new StubCurrentUser(true, 2, "alice", false); }
        private static ICurrentUser GuestUser() { return new StubCurrentUser(false, null, null, false); }

        private sealed class StubReadStore : IAdminTestCaseReadStore
        {
            public AdminProblemTestCasesDto Result { get; set; }
            public int Calls { get; private set; }
            public int LastProblemId { get; private set; }

            public Task<AdminProblemTestCasesDto> GetProblemTestCasesAsync(int problemId, CancellationToken cancellationToken)
            {
                Calls++;
                LastProblemId = problemId;
                return Task.FromResult(Result);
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
