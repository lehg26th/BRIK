using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Abstractions;
using BRIK.Application.Admin;
using BRIK.Application.Common;
using BRIK.Application.Problems.Signatures;
using BRIK.Domain.Common;
using BRIK.Domain.Entities;
using BRIK.Domain.Enums;
using BRIK.Domain.Interfaces;
using BRIK.Domain.ValueObjects;
using BRIK.Tests.TestUtilities;
using Xunit;

namespace BRIK.Tests.Application.Admin
{
    public sealed class AdminTestCaseServiceTests
    {
        private const string TwoSumSignature =
            "{\"name\":\"twoSum\",\"params\":[{\"name\":\"nums\",\"type\":\"int[]\"},{\"name\":\"target\",\"type\":\"int\"}],\"returns\":\"int[]\"}";

        private const string EchoStringSignature =
            "{\"name\":\"echo\",\"params\":[{\"name\":\"s\",\"type\":\"string\"}],\"returns\":\"string\"}";

        [Fact]
        public async Task AddAsync_WhenNotAdmin_ReturnsForbiddenWithoutTouchingPersistence()
        {
            var repo = new FakeProblemRepository(CreateDraftProblem(1));
            var uow = new FakeUnitOfWork();
            var service = CreateService(RegularUser(), repo, uow);

            Result<int> result = await service.AddAsync(1, ValidTwoSumRequest(1), CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.Forbidden, result.Error.Type);
            Assert.Equal(0, uow.SaveCount);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-3)]
        public async Task AddAsync_InvalidProblemId_ReturnsNotFound(int problemId)
        {
            var repo = new FakeProblemRepository(CreateDraftProblem(1));
            var uow = new FakeUnitOfWork();
            var service = CreateService(AdminUser(), repo, uow);

            Result<int> result = await service.AddAsync(problemId, ValidTwoSumRequest(1), CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.NotFound, result.Error.Type);
            Assert.Equal(0, uow.SaveCount);
        }

        [Fact]
        public async Task AddAsync_MissingProblem_ReturnsNotFound()
        {
            var service = CreateService(AdminUser(), new FakeProblemRepository(), new FakeUnitOfWork());

            Result<int> result = await service.AddAsync(999, ValidTwoSumRequest(1), CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.NotFound, result.Error.Type);
        }

        [Fact]
        public async Task AddAsync_NullRequest_ReturnsValidationError()
        {
            var service = CreateService(AdminUser(), new FakeProblemRepository(CreateDraftProblem(1)), new FakeUnitOfWork());

            Result<int> result = await service.AddAsync(1, null, CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.Validation, result.Error.Type);
            Assert.Equal(AdminTestCaseErrorCodes.RequestRequired, result.Error.Code);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public async Task AddAsync_OrderBelowMin_ReturnsOrderInvalid(int badOrder)
        {
            var service = CreateService(AdminUser(), new FakeProblemRepository(CreateDraftProblem(1)), new FakeUnitOfWork());

            Result<int> result = await service.AddAsync(1, ValidTwoSumRequest(badOrder), CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.Validation, result.Error.Type);
            Assert.Equal(AdminTestCaseErrorCodes.OrderInvalid, result.Error.Code);
        }

        [Theory]
        [InlineData("")]
        [InlineData("   \r\n\t  ")]
        public async Task AddAsync_BlankInput_ReturnsInputRequired(string blankInput)
        {
            var service = CreateService(AdminUser(), new FakeProblemRepository(CreateDraftProblem(1)), new FakeUnitOfWork());

            Result<int> result = await service.AddAsync(1, new SaveAdminTestCaseRequest(1, blankInput, "[0,1]", false), CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.Validation, result.Error.Type);
            Assert.Equal(AdminTestCaseErrorCodes.InputRequired, result.Error.Code);
        }

        [Theory]
        [InlineData("")]
        [InlineData("   \n  ")]
        public async Task AddAsync_BlankExpectedOutput_ReturnsExpectedOutputRequired(string blankExpected)
        {
            var service = CreateService(AdminUser(), new FakeProblemRepository(CreateDraftProblem(1)), new FakeUnitOfWork());

            Result<int> result = await service.AddAsync(1, new SaveAdminTestCaseRequest(1, "[2,7]\n9", blankExpected, false), CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.Validation, result.Error.Type);
            Assert.Equal(AdminTestCaseErrorCodes.ExpectedOutputRequired, result.Error.Code);
        }

        [Fact]
        public async Task AddAsync_InputWrongLineCount_ReturnsSignatureInputValidationError()
        {
            var uow = new FakeUnitOfWork();
            var service = CreateService(AdminUser(), new FakeProblemRepository(CreateDraftProblem(1)), uow);

            Result<int> result = await service.AddAsync(1, new SaveAdminTestCaseRequest(1, "[2,7,11,15]", "[0,1]", false), CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.Validation, result.Error.Type);
            Assert.Equal(SignatureErrorCodes.TestCaseInvalidInput, result.Error.Code);
            Assert.Equal(0, uow.SaveCount);
        }

        [Fact]
        public async Task AddAsync_ExpectedNotCompactJson_ReturnsSignatureExpectedValidationError()
        {
            var uow = new FakeUnitOfWork();
            var service = CreateService(AdminUser(), new FakeProblemRepository(CreateDraftProblem(1)), uow);

            // BR-25(a): compact JSON required ([0,1], not [0, 1])
            Result<int> result = await service.AddAsync(1, new SaveAdminTestCaseRequest(1, "[2,7]\n9", "[0, 1]", false), CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.Validation, result.Error.Type);
            Assert.Equal(SignatureErrorCodes.TestCaseInvalidExpectedOutput, result.Error.Code);
            Assert.Equal(0, uow.SaveCount);
        }

        [Fact]
        public async Task AddAsync_DuplicateOrder_ReturnsOrderDuplicateWithoutSaving()
        {
            Problem problem = CreateDraftProblem(1);
            problem.AddTestCase("[2,7]\n9", "[0,1]", false, 1, DomainTestHelper.Now).WithId(10);
            var uow = new FakeUnitOfWork();
            var service = CreateService(AdminUser(), new FakeProblemRepository(problem), uow);

            Result<int> result = await service.AddAsync(1, ValidTwoSumRequest(1), CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(DomainErrorCodes.TestCaseOrderDuplicate, result.Error.Code);
            Assert.Equal(0, uow.SaveCount);
        }

        [Fact]
        public async Task AddAsync_ConcurrentUniqueViolationOnSave_ReturnsConflict()
        {
            var uow = new FakeUnitOfWork { ThrowUniqueViolationOnSave = true };
            var service = CreateService(AdminUser(), new FakeProblemRepository(CreateDraftProblem(1)), uow);

            Result<int> result = await service.AddAsync(1, ValidTwoSumRequest(1), CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.Conflict, result.Error.Type);
            Assert.Equal(DomainErrorCodes.TestCaseOrderDuplicate, result.Error.Code);
        }

        [Fact]
        public async Task AddAsync_ValidRequestWithTrailingSpacesAndHtmlChars_PreservesVerbatimAndSaves()
        {
            Problem problem = Problem.Create("Echo", Slug.Create("echo"), "Desc", Difficulty.Easy, EchoStringSignature, 2000, 256, DomainTestHelper.Now).WithId(5);
            var uow = new FakeUnitOfWork { NextAssignedTestCaseId = 42 };
            var service = CreateService(AdminUser(), new FakeProblemRepository(problem), uow);

            const string verbatimInput = "  \"<script>alert(1)</script>\"  \n";
            const string verbatimExpected = "\"<script>alert(1)</script>\"  ";

            Result<int> result = await service.AddAsync(5, new SaveAdminTestCaseRequest(1, verbatimInput, verbatimExpected, isHidden: true), CancellationToken.None);

            Assert.True(result.IsSuccess);
            Assert.Equal(42, result.Value);
            Assert.Equal(1, uow.SaveCount);

            TestCase added = Assert.Single(problem.TestCases);
            Assert.Equal(verbatimInput, added.Input);
            Assert.Equal(verbatimExpected, added.ExpectedOutput);
            Assert.True(added.IsHidden);
            Assert.Equal(1, added.Order);
        }

        [Fact]
        public async Task UpdateAsync_TestCaseBelongsToAnotherProblem_ReturnsNotFound()
        {
            Problem problem1 = CreateDraftProblem(1);
            problem1.AddTestCase("[2,7]\n9", "[0,1]", false, 1, DomainTestHelper.Now).WithId(10);
            Problem problem2 = CreateDraftProblem(2);
            problem2.AddTestCase("[3,3]\n6", "[0,1]", false, 1, DomainTestHelper.Now).WithId(20);

            var uow = new FakeUnitOfWork();
            var service = CreateService(AdminUser(), new FakeProblemRepository(problem1, problem2), uow);

            Result result = await service.UpdateAsync(1, 20, ValidTwoSumRequest(2), CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.NotFound, result.Error.Type);
            Assert.Equal(0, uow.SaveCount);
        }

        [Fact]
        public async Task UpdateAsync_PublishedProblemLastHiddenToSample_BlockedByBR17()
        {
            Problem published = CreatePublishedProblem(1, out int sampleId, out int hiddenId);
            var uow = new FakeUnitOfWork();
            var service = CreateService(AdminUser(), new FakeProblemRepository(published), uow);

            Result result = await service.UpdateAsync(1, hiddenId, new SaveAdminTestCaseRequest(2, "[3,3]\n6", "[0,1]", isHidden: false), CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.Validation, result.Error.Type);
            Assert.Equal(DomainErrorCodes.ProblemPublishedRequiresTests, result.Error.Code);
            Assert.Equal(0, uow.SaveCount);
            Assert.True(published.FindTestCase(hiddenId).IsHidden);
            Assert.True(sampleId > 0);
        }

        [Fact]
        public async Task UpdateAsync_ValidChanges_UpdatesOrderInputExpectedAndHiddenFlag()
        {
            Problem problem = CreateDraftProblem(1);
            TestCase tc = problem.AddTestCase("[2,7]\n9", "[0,1]", false, 1, DomainTestHelper.Now).WithId(10);
            var uow = new FakeUnitOfWork();
            var service = CreateService(AdminUser(), new FakeProblemRepository(problem), uow);

            Result result = await service.UpdateAsync(1, 10, new SaveAdminTestCaseRequest(3, "[3,2,4]\n6", "[1,2]", isHidden: true), CancellationToken.None);

            Assert.True(result.IsSuccess);
            Assert.Equal(1, uow.SaveCount);
            Assert.Equal(3, tc.Order);
            Assert.Equal("[3,2,4]\n6", tc.Input);
            Assert.Equal("[1,2]", tc.ExpectedOutput);
            Assert.True(tc.IsHidden);
        }

        [Fact]
        public async Task DeleteAsync_WhenNotAdmin_ReturnsForbidden()
        {
            Problem problem = CreateDraftProblem(1);
            problem.AddTestCase("[2,7]\n9", "[0,1]", false, 1, DomainTestHelper.Now).WithId(10);
            var repo = new FakeProblemRepository(problem);
            var uow = new FakeUnitOfWork();
            var service = CreateService(RegularUser(), repo, uow);

            Result result = await service.DeleteAsync(1, 10, CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.Forbidden, result.Error.Type);
            Assert.Empty(repo.DeletedTestCases);
            Assert.Equal(0, uow.SaveCount);
        }

        [Fact]
        public async Task DeleteAsync_PublishedProblemLastSample_BlockedByBR17WithoutDeleting()
        {
            Problem published = CreatePublishedProblem(1, out int sampleId, out _);
            var repo = new FakeProblemRepository(published);
            var uow = new FakeUnitOfWork();
            var service = CreateService(AdminUser(), repo, uow);

            Result result = await service.DeleteAsync(1, sampleId, CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(DomainErrorCodes.ProblemPublishedRequiresTests, result.Error.Code);
            Assert.Empty(repo.DeletedTestCases);
            Assert.Equal(0, uow.SaveCount);
        }

        [Fact]
        public async Task DeleteAsync_TestCaseBelongsToAnotherProblem_ReturnsNotFound()
        {
            Problem problem1 = CreateDraftProblem(1);
            Problem problem2 = CreateDraftProblem(2);
            problem2.AddTestCase("[2,7]\n9", "[0,1]", false, 1, DomainTestHelper.Now).WithId(20);
            var repo = new FakeProblemRepository(problem1, problem2);
            var uow = new FakeUnitOfWork();
            var service = CreateService(AdminUser(), repo, uow);

            Result result = await service.DeleteAsync(1, 20, CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.NotFound, result.Error.Type);
            Assert.Empty(repo.DeletedTestCases);
            Assert.Equal(0, uow.SaveCount);
        }

        [Fact]
        public async Task DeleteAsync_ValidTestCase_CallsRemoveTestCaseAndRepositoryDeleteTestCase()
        {
            Problem problem = CreateDraftProblem(1);
            TestCase tc = problem.AddTestCase("[2,7]\n9", "[0,1]", false, 1, DomainTestHelper.Now).WithId(10);
            var repo = new FakeProblemRepository(problem);
            var uow = new FakeUnitOfWork();
            var service = CreateService(AdminUser(), repo, uow);

            Result result = await service.DeleteAsync(1, 10, CancellationToken.None);

            Assert.True(result.IsSuccess);
            Assert.Empty(problem.TestCases);
            TestCase deleted = Assert.Single(repo.DeletedTestCases);
            Assert.Same(tc, deleted);
            Assert.Equal(1, uow.SaveCount);
        }

        private static AdminTestCaseService CreateService(ICurrentUser user, FakeProblemRepository repo, FakeUnitOfWork uow)
        {
            uow.BindProblems(repo);
            return new AdminTestCaseService(
                user,
                repo,
                new FunctionSignatureParser(),
                new TestCaseFormatValidator(),
                uow,
                new FixedClock(DomainTestHelper.Now));
        }

        private static Problem CreateDraftProblem(int id)
        {
            return Problem.Create("Two Sum " + id, Slug.Create("two-sum-" + id), "Desc", Difficulty.Easy, TwoSumSignature, 2000, 256, DomainTestHelper.Now).WithId(id);
        }

        private static Problem CreatePublishedProblem(int id, out int sampleId, out int hiddenId)
        {
            Problem problem = CreateDraftProblem(id);
            sampleId = 100 + id;
            hiddenId = 200 + id;
            problem.AddTestCase("[2,7]\n9", "[0,1]", false, 1, DomainTestHelper.Now).WithId(sampleId);
            problem.AddTestCase("[3,3]\n6", "[0,1]", true, 2, DomainTestHelper.Now).WithId(hiddenId);
            problem.Publish();
            return problem;
        }

        private static SaveAdminTestCaseRequest ValidTwoSumRequest(int order)
        {
            return new SaveAdminTestCaseRequest(order, "[2,7,11,15]\n9", "[0,1]", false);
        }

        private static ICurrentUser AdminUser() { return new StubCurrentUser(true, 1, "admin", true); }
        private static ICurrentUser RegularUser() { return new StubCurrentUser(true, 2, "alice", false); }

        private sealed class FakeProblemRepository : IProblemRepository
        {
            public List<Problem> Store { get; private set; }
            public List<TestCase> DeletedTestCases { get; private set; }

            public FakeProblemRepository(params Problem[] seed)
            {
                Store = new List<Problem>(seed);
                DeletedTestCases = new List<TestCase>();
            }

            public Task<Problem> GetForUpdateAsync(int id, CancellationToken cancellationToken)
            {
                return Task.FromResult(Store.FirstOrDefault(p => p.Id == id));
            }

            public Task<bool> ExistsBySlugAsync(Slug slug, int? excludeProblemId, CancellationToken cancellationToken)
            {
                return Task.FromResult(false);
            }

            public Task<bool> IsPublishedAsync(int id, CancellationToken cancellationToken)
            {
                Problem p = Store.FirstOrDefault(x => x.Id == id);
                return Task.FromResult(p != null && p.IsPublished);
            }

            public void Add(Problem problem)
            {
                Store.Add(problem);
            }

            public void DeleteTestCase(TestCase testCase)
            {
                DeletedTestCases.Add(testCase);
            }
        }

        private sealed class FakeUnitOfWork : IUnitOfWork
        {
            private FakeProblemRepository _repo;
            public int SaveCount { get; private set; }
            public bool ThrowUniqueViolationOnSave { get; set; }
            public int NextAssignedTestCaseId { get; set; } = 1;

            public void BindProblems(FakeProblemRepository repo)
            {
                _repo = repo;
            }

            public Task<int> SaveChangesAsync(CancellationToken cancellationToken)
            {
                if (ThrowUniqueViolationOnSave)
                {
                    throw new UniqueConstraintViolationException("IX_TestCases_ProblemId_Order");
                }

                SaveCount++;
                if (_repo != null)
                {
                    foreach (Problem problem in _repo.Store)
                    {
                        foreach (TestCase tc in problem.TestCases.Where(t => t.Id == 0))
                        {
                            tc.WithId(NextAssignedTestCaseId++);
                        }
                    }
                }

                return Task.FromResult(1);
            }
        }

        private sealed class FixedClock : IClock
        {
            public FixedClock(DateTime utcNow) { UtcNow = utcNow; }
            public DateTime UtcNow { get; private set; }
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
