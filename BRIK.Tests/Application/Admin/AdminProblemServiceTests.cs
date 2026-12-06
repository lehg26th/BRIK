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
    public sealed class AdminProblemServiceTests
    {
        private const string TwoSumSignature =
            "{\"name\":\"twoSum\",\"params\":[{\"name\":\"nums\",\"type\":\"int[]\"},{\"name\":\"target\",\"type\":\"int\"}],\"returns\":\"int[]\"}";

        private const string SingleIntSignature =
            "{\"name\":\"solve\",\"params\":[{\"name\":\"x\",\"type\":\"int\"}],\"returns\":\"int\"}";

        [Fact]
        public async Task CreateAsync_WhenNotAdmin_ReturnsForbiddenWithoutTouchingPersistence()
        {
            var problems = new FakeProblemRepository();
            var uow = new FakeUnitOfWork();
            var service = CreateService(RegularUser(), problems, new FakeTagRepository(), uow);

            Result<int> result = await service.CreateAsync(ValidRequest(), CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.Forbidden, result.Error.Type);
            Assert.Empty(problems.Added);
            Assert.Equal(0, uow.SaveCount);
        }

        [Fact]
        public async Task CreateAsync_NullRequest_ReturnsValidationError()
        {
            var service = CreateService(AdminUser(), new FakeProblemRepository(), new FakeTagRepository(), new FakeUnitOfWork());

            Result<int> result = await service.CreateAsync(null, CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.Validation, result.Error.Type);
            Assert.Equal(AdminProblemErrorCodes.RequestRequired, result.Error.Code);
        }

        [Fact]
        public async Task CreateAsync_BlankTitle_ReturnsTitleRequired()
        {
            var service = CreateService(AdminUser(), new FakeProblemRepository(), new FakeTagRepository(), new FakeUnitOfWork());
            var request = new SaveAdminProblemRequest("   ", "two-sum", "Desc", Difficulty.Easy, TwoSumSignature, 2000, 256, null);

            Result<int> result = await service.CreateAsync(request, CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(AdminProblemErrorCodes.TitleRequired, result.Error.Code);
        }

        [Fact]
        public async Task CreateAsync_TitleOverMaxLength_ReturnsTitleTooLong()
        {
            var service = CreateService(AdminUser(), new FakeProblemRepository(), new FakeTagRepository(), new FakeUnitOfWork());
            var request = new SaveAdminProblemRequest(new string('A', Problem.MaxTitleLength + 1), "two-sum", "Desc", Difficulty.Easy, TwoSumSignature, 2000, 256, null);

            Result<int> result = await service.CreateAsync(request, CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(AdminProblemErrorCodes.TitleTooLong, result.Error.Code);
        }

        [Fact]
        public async Task CreateAsync_BlankDescription_ReturnsDescriptionRequired()
        {
            var service = CreateService(AdminUser(), new FakeProblemRepository(), new FakeTagRepository(), new FakeUnitOfWork());
            var request = new SaveAdminProblemRequest("Two Sum", "two-sum", "   ", Difficulty.Easy, TwoSumSignature, 2000, 256, null);

            Result<int> result = await service.CreateAsync(request, CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(AdminProblemErrorCodes.DescriptionRequired, result.Error.Code);
        }

        [Fact]
        public async Task CreateAsync_UndefinedDifficulty_ReturnsDifficultyInvalid()
        {
            var service = CreateService(AdminUser(), new FakeProblemRepository(), new FakeTagRepository(), new FakeUnitOfWork());
            var request = new SaveAdminProblemRequest("Two Sum", "two-sum", "Desc", (Difficulty)99, TwoSumSignature, 2000, 256, null);

            Result<int> result = await service.CreateAsync(request, CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(AdminProblemErrorCodes.DifficultyInvalid, result.Error.Code);
        }

        [Fact]
        public async Task CreateAsync_ValidRequest_CreatesDraftWithNormalizedSlugAndTags()
        {
            Tag arrayTag = Tag.Create("Array", DomainTestHelper.Now).WithId(1);
            Tag mathTag = Tag.Create("Math", DomainTestHelper.Now).WithId(2);
            var problems = new FakeProblemRepository { NextId = 42 };
            var tags = new FakeTagRepository(arrayTag, mathTag);
            var uow = new FakeUnitOfWork();
            var service = CreateService(AdminUser(), problems, tags, uow);

            var request = new SaveAdminProblemRequest(
                "  Two Sum II  ",
                "  TWO-SUM-2 ",
                "Statement line 1\n<script>alert(1)</script>",
                Difficulty.Medium,
                " " + TwoSumSignature + " ",
                null,
                null,
                new[] { 1, 2, 1 });

            Result<int> result = await service.CreateAsync(request, CancellationToken.None);

            Assert.True(result.IsSuccess);
            Assert.Equal(42, result.Value);
            Assert.Single(problems.Added);
            Problem created = problems.Added[0];
            Assert.Equal("Two Sum II", created.Title);
            Assert.Equal("two-sum-2", created.Slug.Value);
            Assert.Equal("Statement line 1\n<script>alert(1)</script>", created.Description);
            Assert.Equal(ProblemStatus.Draft, created.Status);
            Assert.Equal(Problem.DefaultTimeLimitMs, created.TimeLimitMs);
            Assert.Equal(Problem.DefaultMemoryLimitMb, created.MemoryLimitMb);
            Assert.Equal(TwoSumSignature, created.FunctionSignature);
            Assert.Equal(2, created.Tags.Count);
            Assert.Equal(1, uow.SaveCount);
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData("Invalid Slug!")]
        [InlineData("-leading-dash")]
        [InlineData("double--dash")]
        public async Task CreateAsync_InvalidSlug_ReturnsValidationError(string badSlug)
        {
            var problems = new FakeProblemRepository();
            var service = CreateService(AdminUser(), problems, new FakeTagRepository(), new FakeUnitOfWork());
            var request = new SaveAdminProblemRequest("Title", badSlug, "Desc", Difficulty.Easy, TwoSumSignature, 2000, 256, null);

            Result<int> result = await service.CreateAsync(request, CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.Validation, result.Error.Type);
            Assert.Equal(DomainErrorCodes.SlugInvalid, result.Error.Code);
            Assert.Empty(problems.Added);
        }

        [Fact]
        public async Task CreateAsync_InvalidSignature_ReturnsSignatureInvalid()
        {
            var service = CreateService(AdminUser(), new FakeProblemRepository(), new FakeTagRepository(), new FakeUnitOfWork());
            var request = new SaveAdminProblemRequest(
                "Title",
                "valid-slug",
                "Desc",
                Difficulty.Easy,
                "{\"name\":\"twoSum\",\"params\":[],\"returns\":\"int\"}",
                2000,
                256,
                null);

            Result<int> result = await service.CreateAsync(request, CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.Validation, result.Error.Type);
            Assert.Equal(SignatureErrorCodes.SignatureInvalid, result.Error.Code);
        }

        [Theory]
        [InlineData(0, 256, AdminProblemErrorCodes.TimeLimitOutOfRange)]
        [InlineData(10001, 256, AdminProblemErrorCodes.TimeLimitOutOfRange)]
        [InlineData(2000, 0, AdminProblemErrorCodes.MemoryLimitOutOfRange)]
        [InlineData(2000, 1025, AdminProblemErrorCodes.MemoryLimitOutOfRange)]
        public async Task CreateAsync_OutOfRangeLimits_ReturnsValidationError(int timeLimit, int memoryLimit, string expectedCode)
        {
            var service = CreateService(AdminUser(), new FakeProblemRepository(), new FakeTagRepository(), new FakeUnitOfWork());
            var request = new SaveAdminProblemRequest("Title", "valid-slug", "Desc", Difficulty.Easy, TwoSumSignature, timeLimit, memoryLimit, null);

            Result<int> result = await service.CreateAsync(request, CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.Validation, result.Error.Type);
            Assert.Equal(expectedCode, result.Error.Code);
        }

        [Fact]
        public async Task CreateAsync_UnknownTagId_ReturnsValidationError()
        {
            var tag1 = Tag.Create("Array", DomainTestHelper.Now).WithId(1);
            var service = CreateService(AdminUser(), new FakeProblemRepository(), new FakeTagRepository(tag1), new FakeUnitOfWork());
            var request = new SaveAdminProblemRequest("Title", "valid-slug", "Desc", Difficulty.Easy, TwoSumSignature, 2000, 256, new[] { 1, 999 });

            Result<int> result = await service.CreateAsync(request, CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.Validation, result.Error.Type);
            Assert.Equal(AdminProblemErrorCodes.TagNotFound, result.Error.Code);
        }

        [Fact]
        public async Task CreateAsync_DuplicateSlugDetectedOnPreCheck_ReturnsConflict()
        {
            var problems = new FakeProblemRepository { SlugExists = true };
            var service = CreateService(AdminUser(), problems, new FakeTagRepository(), new FakeUnitOfWork());

            Result<int> result = await service.CreateAsync(ValidRequest(), CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.Conflict, result.Error.Type);
            Assert.Equal(AdminProblemErrorCodes.SlugDuplicate, result.Error.Code);
        }

        [Fact]
        public async Task CreateAsync_DuplicateSlugOnUniqueConstraintRace_ReturnsConflict()
        {
            var problems = new FakeProblemRepository { SlugExists = false };
            var uow = new FakeUnitOfWork { ThrowUniqueViolation = true };
            var service = CreateService(AdminUser(), problems, new FakeTagRepository(), uow);

            Result<int> result = await service.CreateAsync(ValidRequest(), CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.Conflict, result.Error.Type);
            Assert.Equal(AdminProblemErrorCodes.SlugDuplicate, result.Error.Code);
        }

        [Fact]
        public async Task UpdateAsync_WhenNotAdmin_ReturnsForbidden()
        {
            var service = CreateService(RegularUser(), new FakeProblemRepository(), new FakeTagRepository(), new FakeUnitOfWork());

            Result result = await service.UpdateAsync(1, ValidRequest(), CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.Forbidden, result.Error.Type);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public async Task UpdateAsync_NonPositiveId_ReturnsNotFound(int invalidId)
        {
            var service = CreateService(AdminUser(), new FakeProblemRepository(), new FakeTagRepository(), new FakeUnitOfWork());

            Result result = await service.UpdateAsync(invalidId, ValidRequest(), CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.NotFound, result.Error.Type);
        }

        [Fact]
        public async Task UpdateAsync_MissingProblem_ReturnsNotFound()
        {
            var problems = new FakeProblemRepository { ForUpdateProblem = null };
            var service = CreateService(AdminUser(), problems, new FakeTagRepository(), new FakeUnitOfWork());

            Result result = await service.UpdateAsync(77, ValidRequest(), CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.NotFound, result.Error.Type);
        }

        [Fact]
        public async Task UpdateAsync_PublishedProblem_UpdatesDetailsAndPreservesPublishedStatus()
        {
            Problem problem = CreatePublishedProblemWithTwoSumTests(10);
            Tag tag = Tag.Create("Hash Table", DomainTestHelper.Now).WithId(5);
            var problems = new FakeProblemRepository { ForUpdateProblem = problem };
            var uow = new FakeUnitOfWork();
            var service = CreateService(AdminUser(), problems, new FakeTagRepository(tag), uow);

            var request = new SaveAdminProblemRequest(
                "Two Sum Updated",
                "two-sum",
                "Updated markdown",
                Difficulty.Medium,
                TwoSumSignature,
                3000,
                512,
                new[] { 5 });

            Result result = await service.UpdateAsync(10, request, CancellationToken.None);

            Assert.True(result.IsSuccess);
            Assert.Equal(10, problems.LastExcludeProblemIdChecked);
            Assert.Equal("Two Sum Updated", problem.Title);
            Assert.Equal(Difficulty.Medium, problem.Difficulty);
            Assert.Equal(3000, problem.TimeLimitMs);
            Assert.Equal(512, problem.MemoryLimitMb);
            Assert.Equal(ProblemStatus.Published, problem.Status);
            Assert.Single(problem.Tags);
            Assert.Equal(1, uow.SaveCount);
        }

        [Fact]
        public async Task UpdateAsync_Q31_SignatureChangedAndIncompatibleWithExistingTests_RejectsSaveAndIdentifiesTestOrder()
        {
            Problem problem = CreatePublishedProblemWithTwoSumTests(10);
            var problems = new FakeProblemRepository { ForUpdateProblem = problem };
            var uow = new FakeUnitOfWork();
            var service = CreateService(AdminUser(), problems, new FakeTagRepository(), uow);

            // Change signature from (nums: int[], target: int) -> int[] to (x: int) -> int; existing tests have 2 lines.
            var request = new SaveAdminProblemRequest(
                problem.Title,
                problem.Slug.Value,
                problem.Description,
                problem.Difficulty,
                SingleIntSignature,
                problem.TimeLimitMs,
                problem.MemoryLimitMb,
                null);

            Result result = await service.UpdateAsync(10, request, CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.Validation, result.Error.Type);
            Assert.Equal(AdminProblemErrorCodes.SignatureIncompatibleWithTests, result.Error.Code);
            Assert.Contains("#1", result.Error.Message);
            Assert.Equal(TwoSumSignature, problem.FunctionSignature);
            Assert.Equal(0, uow.SaveCount);
        }

        [Fact]
        public async Task UpdateAsync_Q31_SignatureChangedButCompatibleWithExistingTests_AllowsSave()
        {
            Problem problem = CreatePublishedProblemWithTwoSumTests(10);
            var problems = new FakeProblemRepository { ForUpdateProblem = problem };
            var uow = new FakeUnitOfWork();
            var service = CreateService(AdminUser(), problems, new FakeTagRepository(), uow);

            // Rename function/parameters while keeping compatible types (int[], int) -> int[].
            const string renamedCompatibleSignature =
                "{\"name\":\"findPair\",\"params\":[{\"name\":\"arr\",\"type\":\"int[]\"},{\"name\":\"k\",\"type\":\"int\"}],\"returns\":\"int[]\"}";

            var request = new SaveAdminProblemRequest(
                problem.Title,
                problem.Slug.Value,
                problem.Description,
                problem.Difficulty,
                renamedCompatibleSignature,
                problem.TimeLimitMs,
                problem.MemoryLimitMb,
                null);

            Result result = await service.UpdateAsync(10, request, CancellationToken.None);

            Assert.True(result.IsSuccess);
            Assert.Equal(renamedCompatibleSignature, problem.FunctionSignature);
            Assert.Equal(1, uow.SaveCount);
        }

        [Fact]
        public async Task UpdateAsync_Q31_SignatureReturnTypeIncompatibleWithExpectedOutput_RejectsSave()
        {
            Problem problem = CreatePublishedProblemWithTwoSumTests(10);
            var problems = new FakeProblemRepository { ForUpdateProblem = problem };
            var uow = new FakeUnitOfWork();
            var service = CreateService(AdminUser(), problems, new FakeTagRepository(), uow);

            // Input types stay (int[], int), but return type changes from int[] to bool; [0,1] fails bool check.
            const string wrongReturnTypeSignature =
                "{\"name\":\"twoSum\",\"params\":[{\"name\":\"nums\",\"type\":\"int[]\"},{\"name\":\"target\",\"type\":\"int\"}],\"returns\":\"bool\"}";

            var request = new SaveAdminProblemRequest(
                problem.Title,
                problem.Slug.Value,
                problem.Description,
                problem.Difficulty,
                wrongReturnTypeSignature,
                problem.TimeLimitMs,
                problem.MemoryLimitMb,
                null);

            Result result = await service.UpdateAsync(10, request, CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(AdminProblemErrorCodes.SignatureIncompatibleWithTests, result.Error.Code);
            Assert.Contains("#1", result.Error.Message);
            Assert.Equal(0, uow.SaveCount);
        }

        [Theory]
        [InlineData(true, false)]
        [InlineData(false, false)]
        public async Task PublishAsync_WhenNotAdminOrUnauthenticated_ReturnsForbiddenWithoutTouchingPersistence(
            bool isAuthenticated,
            bool isAdmin)
        {
            Problem draft = CreateDraftProblemWithTests(10, 1, 1);
            var problems = new FakeProblemRepository { ForUpdateProblem = draft };
            var uow = new FakeUnitOfWork();
            var service = CreateService(CreateCurrentUser(isAuthenticated, isAdmin), problems, new FakeTagRepository(), uow);

            Result result = await service.PublishAsync(10, CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.Forbidden, result.Error.Type);
            Assert.Equal(ProblemStatus.Draft, draft.Status);
            Assert.Equal(0, problems.GetForUpdateCalls);
            Assert.Equal(0, uow.SaveCount);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public async Task PublishAsync_NonPositiveId_ReturnsNotFoundWithoutTouchingPersistence(int invalidId)
        {
            var problems = new FakeProblemRepository { ForUpdateProblem = CreateDraftProblemWithTests(10, 1, 1) };
            var uow = new FakeUnitOfWork();
            var service = CreateService(AdminUser(), problems, new FakeTagRepository(), uow);

            Result result = await service.PublishAsync(invalidId, CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.NotFound, result.Error.Type);
            Assert.Equal("Problem.NotFound", result.Error.Code);
            Assert.Equal(0, problems.GetForUpdateCalls);
            Assert.Equal(0, uow.SaveCount);
        }

        [Fact]
        public async Task PublishAsync_MissingProblem_ReturnsNotFoundWithoutSaving()
        {
            var problems = new FakeProblemRepository { ForUpdateProblem = null };
            var uow = new FakeUnitOfWork();
            var service = CreateService(AdminUser(), problems, new FakeTagRepository(), uow);

            Result result = await service.PublishAsync(77, CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.NotFound, result.Error.Type);
            Assert.Equal("Problem.NotFound", result.Error.Code);
            Assert.Equal(1, problems.GetForUpdateCalls);
            Assert.Equal(77, problems.LastGetForUpdateId);
            Assert.Equal(0, uow.SaveCount);
        }

        [Theory]
        [InlineData(0, 0)]
        [InlineData(1, 0)]
        [InlineData(0, 1)]
        public async Task PublishAsync_DraftMissingRequiredTests_ReturnsPublishRequiresTestsWithoutSaving(
            int sampleCount,
            int hiddenCount)
        {
            Problem problem = CreateDraftProblemWithTests(10, sampleCount, hiddenCount);
            var problems = new FakeProblemRepository { ForUpdateProblem = problem };
            var uow = new FakeUnitOfWork();
            var service = CreateService(AdminUser(), problems, new FakeTagRepository(), uow);

            Result result = await service.PublishAsync(10, CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.Validation, result.Error.Type);
            Assert.Equal(DomainErrorCodes.ProblemPublishRequiresTests, result.Error.Code);
            Assert.Equal(DomainErrorMessages.GetMessage(DomainErrorCodes.ProblemPublishRequiresTests), result.Error.Message);
            Assert.Equal(ProblemStatus.Draft, problem.Status);
            Assert.Equal(0, uow.SaveCount);
        }

        [Theory]
        [InlineData(1, 1)]
        [InlineData(2, 3)]
        public async Task PublishAsync_DraftWithSampleAndHiddenTests_PublishesAndSaves(
            int sampleCount,
            int hiddenCount)
        {
            Problem problem = CreateDraftProblemWithTests(10, sampleCount, hiddenCount);
            var problems = new FakeProblemRepository { ForUpdateProblem = problem };
            var uow = new FakeUnitOfWork();
            var service = CreateService(AdminUser(), problems, new FakeTagRepository(), uow);

            Result result = await service.PublishAsync(10, CancellationToken.None);

            Assert.True(result.IsSuccess);
            Assert.Equal(1, problems.GetForUpdateCalls);
            Assert.Equal(10, problems.LastGetForUpdateId);
            Assert.Equal(ProblemStatus.Published, problem.Status);
            Assert.Equal(1, uow.SaveCount);
        }

        [Theory]
        [InlineData(ProblemStatus.Published)]
        [InlineData(ProblemStatus.Archived)]
        public async Task PublishAsync_WhenAlreadyPublishedOrArchived_ReturnsInvalidTransitionWithoutSaving(
            ProblemStatus initialStatus)
        {
            Problem problem = CreateProblemInStatus(10, initialStatus);
            var problems = new FakeProblemRepository { ForUpdateProblem = problem };
            var uow = new FakeUnitOfWork();
            var service = CreateService(AdminUser(), problems, new FakeTagRepository(), uow);

            Result result = await service.PublishAsync(10, CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.Validation, result.Error.Type);
            Assert.Equal(DomainErrorCodes.ProblemInvalidTransition, result.Error.Code);
            Assert.Equal(DomainErrorMessages.GetMessage(DomainErrorCodes.ProblemInvalidTransition), result.Error.Message);
            Assert.Equal(initialStatus, problem.Status);
            Assert.Equal(0, uow.SaveCount);
        }

        [Theory]
        [InlineData(true, false)]
        [InlineData(false, false)]
        public async Task ArchiveAsync_WhenNotAdminOrUnauthenticated_ReturnsForbiddenWithoutTouchingPersistence(
            bool isAuthenticated,
            bool isAdmin)
        {
            Problem published = CreateProblemInStatus(10, ProblemStatus.Published);
            var problems = new FakeProblemRepository { ForUpdateProblem = published };
            var uow = new FakeUnitOfWork();
            var service = CreateService(CreateCurrentUser(isAuthenticated, isAdmin), problems, new FakeTagRepository(), uow);

            Result result = await service.ArchiveAsync(10, CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.Forbidden, result.Error.Type);
            Assert.Equal(ProblemStatus.Published, published.Status);
            Assert.Equal(0, problems.GetForUpdateCalls);
            Assert.Equal(0, uow.SaveCount);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public async Task ArchiveAsync_NonPositiveId_ReturnsNotFoundWithoutTouchingPersistence(int invalidId)
        {
            var problems = new FakeProblemRepository { ForUpdateProblem = CreateProblemInStatus(10, ProblemStatus.Published) };
            var uow = new FakeUnitOfWork();
            var service = CreateService(AdminUser(), problems, new FakeTagRepository(), uow);

            Result result = await service.ArchiveAsync(invalidId, CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.NotFound, result.Error.Type);
            Assert.Equal("Problem.NotFound", result.Error.Code);
            Assert.Equal(0, problems.GetForUpdateCalls);
            Assert.Equal(0, uow.SaveCount);
        }

        [Fact]
        public async Task ArchiveAsync_MissingProblem_ReturnsNotFoundWithoutSaving()
        {
            var problems = new FakeProblemRepository { ForUpdateProblem = null };
            var uow = new FakeUnitOfWork();
            var service = CreateService(AdminUser(), problems, new FakeTagRepository(), uow);

            Result result = await service.ArchiveAsync(88, CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.NotFound, result.Error.Type);
            Assert.Equal("Problem.NotFound", result.Error.Code);
            Assert.Equal(1, problems.GetForUpdateCalls);
            Assert.Equal(88, problems.LastGetForUpdateId);
            Assert.Equal(0, uow.SaveCount);
        }

        [Theory]
        [InlineData(ProblemStatus.Draft)]
        [InlineData(ProblemStatus.Archived)]
        public async Task ArchiveAsync_WhenDraftOrArchived_ReturnsInvalidTransitionWithoutSaving(
            ProblemStatus initialStatus)
        {
            Problem problem = CreateProblemInStatus(10, initialStatus);
            var problems = new FakeProblemRepository { ForUpdateProblem = problem };
            var uow = new FakeUnitOfWork();
            var service = CreateService(AdminUser(), problems, new FakeTagRepository(), uow);

            Result result = await service.ArchiveAsync(10, CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Equal(ErrorType.Validation, result.Error.Type);
            Assert.Equal(DomainErrorCodes.ProblemInvalidTransition, result.Error.Code);
            Assert.Equal(DomainErrorMessages.GetMessage(DomainErrorCodes.ProblemInvalidTransition), result.Error.Message);
            Assert.Equal(initialStatus, problem.Status);
            Assert.Equal(0, uow.SaveCount);
        }

        [Fact]
        public async Task ArchiveAsync_WhenPublished_ArchivesAndSaves()
        {
            Problem problem = CreateProblemInStatus(10, ProblemStatus.Published);
            var problems = new FakeProblemRepository { ForUpdateProblem = problem };
            var uow = new FakeUnitOfWork();
            var service = CreateService(AdminUser(), problems, new FakeTagRepository(), uow);

            Result result = await service.ArchiveAsync(10, CancellationToken.None);

            Assert.True(result.IsSuccess);
            Assert.Equal(1, problems.GetForUpdateCalls);
            Assert.Equal(10, problems.LastGetForUpdateId);
            Assert.Equal(ProblemStatus.Archived, problem.Status);
            Assert.Equal(1, uow.SaveCount);
        }

        private static SaveAdminProblemRequest ValidRequest()
        {
            return new SaveAdminProblemRequest(
                "Two Sum",
                "two-sum",
                "Find two numbers.",
                Difficulty.Easy,
                TwoSumSignature,
                2000,
                256,
                null);
        }

        private static Problem CreateDraftProblemWithTests(int id, int sampleCount, int hiddenCount)
        {
            var problem = Problem.Create(
                "Two Sum",
                Slug.Create("two-sum"),
                "Find two indices.",
                Difficulty.Easy,
                TwoSumSignature,
                2000,
                256,
                DomainTestHelper.Now).WithId(id);

            int order = 1;
            for (int i = 0; i < sampleCount; i++)
            {
                problem.AddTestCase("[2,7,11,15]\n9", "[0,1]", false, order++, DomainTestHelper.Now);
            }

            for (int i = 0; i < hiddenCount; i++)
            {
                problem.AddTestCase("[3,2,4]\n6", "[1,2]", true, order++, DomainTestHelper.Now);
            }

            return problem;
        }

        private static Problem CreateProblemInStatus(int id, ProblemStatus status)
        {
            Problem problem = CreateDraftProblemWithTests(id, 1, 1);
            if (status == ProblemStatus.Published || status == ProblemStatus.Archived)
            {
                problem.Publish();
            }

            if (status == ProblemStatus.Archived)
            {
                problem.Archive();
            }

            return problem;
        }

        private static Problem CreatePublishedProblemWithTwoSumTests(int id)
        {
            return CreateProblemInStatus(id, ProblemStatus.Published);
        }

        private static AdminProblemService CreateService(
            ICurrentUser currentUser,
            FakeProblemRepository problems,
            FakeTagRepository tags,
            FakeUnitOfWork uow)
        {
            return new AdminProblemService(
                currentUser,
                problems,
                tags,
                new FunctionSignatureParser(),
                new TestCaseFormatValidator(),
                uow,
                new FakeClock());
        }

        private static ICurrentUser AdminUser()
        {
            return new StubCurrentUser { IsAuthenticated = true, UserId = 1, UserName = "admin", IsAdmin = true };
        }

        private static ICurrentUser RegularUser()
        {
            return new StubCurrentUser { IsAuthenticated = true, UserId = 2, UserName = "alice", IsAdmin = false };
        }

        private static ICurrentUser CreateCurrentUser(bool isAuthenticated, bool isAdmin)
        {
            return new StubCurrentUser
            {
                IsAuthenticated = isAuthenticated,
                UserId = isAuthenticated ? (int?)2 : null,
                UserName = isAuthenticated ? "alice" : null,
                IsAdmin = isAdmin
            };
        }

        private sealed class StubCurrentUser : ICurrentUser
        {
            public bool IsAuthenticated { get; set; }
            public int? UserId { get; set; }
            public string UserName { get; set; }
            public bool IsAdmin { get; set; }
        }

        private sealed class FakeClock : IClock
        {
            public DateTime UtcNow { get { return DomainTestHelper.Now; } }
        }

        private sealed class FakeProblemRepository : IProblemRepository
        {
            public int NextId { get; set; } = 1;
            public bool SlugExists { get; set; }
            public int? LastExcludeProblemIdChecked { get; private set; }
            public int GetForUpdateCalls { get; private set; }
            public int? LastGetForUpdateId { get; private set; }
            public Problem ForUpdateProblem { get; set; }
            public List<Problem> Added { get; } = new List<Problem>();

            public Task<Problem> GetForUpdateAsync(int id, CancellationToken cancellationToken)
            {
                GetForUpdateCalls++;
                LastGetForUpdateId = id;
                return Task.FromResult(ForUpdateProblem);
            }

            public Task<bool> ExistsBySlugAsync(Slug slug, int? excludeProblemId, CancellationToken cancellationToken)
            {
                LastExcludeProblemIdChecked = excludeProblemId;
                return Task.FromResult(SlugExists);
            }

            public void Add(Problem problem)
            {
                if (NextId > 0) problem.WithId(NextId);
                Added.Add(problem);
            }

            public Task<bool> IsPublishedAsync(int id, CancellationToken cancellationToken) { throw new NotImplementedException(); }
            public void DeleteTestCase(TestCase testCase) { throw new NotImplementedException(); }
        }

        private sealed class FakeTagRepository : ITagRepository
        {
            private readonly Dictionary<int, Tag> _tags;

            public FakeTagRepository(params Tag[] tags)
            {
                _tags = tags.ToDictionary(t => t.Id);
            }

            public Task<IReadOnlyList<Tag>> GetByIdsAsync(IEnumerable<int> ids, CancellationToken cancellationToken)
            {
                var found = new List<Tag>();
                foreach (int id in ids)
                {
                    Tag tag;
                    if (_tags.TryGetValue(id, out tag)) found.Add(tag);
                }
                return Task.FromResult<IReadOnlyList<Tag>>(found);
            }

            public Task<Tag> GetByIdAsync(int id, CancellationToken cancellationToken) { throw new NotImplementedException(); }
            public Task<IReadOnlyList<Tag>> GetAllAsync(CancellationToken cancellationToken) { throw new NotImplementedException(); }
            public Task<bool> ExistsByNameAsync(string name, int? excludeTagId, CancellationToken cancellationToken) { throw new NotImplementedException(); }
            public void Add(Tag tag) { throw new NotImplementedException(); }
            public void Remove(Tag tag) { throw new NotImplementedException(); }
        }

        private sealed class FakeUnitOfWork : IUnitOfWork
        {
            public int SaveCount { get; private set; }
            public bool ThrowUniqueViolation { get; set; }

            public Task<int> SaveChangesAsync(CancellationToken cancellationToken)
            {
                if (ThrowUniqueViolation)
                {
                    throw new UniqueConstraintViolationException("Duplicate slug", new Exception());
                }

                SaveCount++;
                return Task.FromResult(1);
            }
        }
    }
}
