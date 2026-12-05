using System;
using System.Threading;
using System.Threading.Tasks;
using BRIK.Application;
using BRIK.Application.Abstractions;
using BRIK.Application.Admin;
using BRIK.Application.Common;
using BRIK.Domain.Common;
using BRIK.Domain.Entities;
using BRIK.Domain.Enums;
using BRIK.Domain.ValueObjects;
using BRIK.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace BRIK.Tests.Infrastructure.Persistence
{
    [Collection(DatabaseCollection.Name)]
    [Trait("Category", "Database")]
    public sealed class EfAdminTestCaseReadStoreTests
    {
        private const string TwoSumSignature =
            "{\"name\":\"twoSum\",\"params\":[{\"name\":\"nums\",\"type\":\"int[]\"},{\"name\":\"target\",\"type\":\"int\"}],\"returns\":\"int[]\"}";

        private static readonly DateTime Now = DatabaseFixture.Now;
        private readonly DatabaseFixture _fx;

        public EfAdminTestCaseReadStoreTests(DatabaseFixture fx)
        {
            _fx = fx;
        }

        [Fact]
        public async Task GetProblemTestCasesAsync_OrdersByOrderAndPreservesHiddenInputsVerbatim()
        {
            string slug = DatabaseFixture.Unique("adm-tc-pub-");
            int problemId;
            const string sampleInput = "[2,7,11,15]\n9   ";
            const string sampleExpected = "[0,1]\n";
            const string hiddenInput = "[3,2,4]\n6";
            const string hiddenExpected = "[1,2]";

            using (var db = _fx.CreateContext())
            {
                Problem problem = CreateProblem("Two Sum TestCases", slug);
                problem.AddTestCase(hiddenInput, hiddenExpected, isHidden: true, order: 2, now: Now);
                problem.AddTestCase(sampleInput, sampleExpected, isHidden: false, order: 1, now: Now);
                problem.Publish();

                db.Problems.Add(problem);
                db.SaveChanges();
                problemId = problem.Id;
            }

            using (ServiceProvider provider = BuildProvider())
            using (IServiceScope scope = provider.CreateScope())
            {
                var store = scope.ServiceProvider.GetRequiredService<IAdminTestCaseReadStore>();
                AdminProblemTestCasesDto dto = await store.GetProblemTestCasesAsync(problemId, CancellationToken.None);

                Assert.NotNull(dto);
                Assert.Equal(problemId, dto.ProblemId);
                Assert.Equal("Two Sum TestCases", dto.ProblemTitle);
                Assert.Equal(slug, dto.ProblemSlug);
                Assert.Equal(ProblemStatus.Published, dto.ProblemStatus);
                Assert.Equal(TwoSumSignature, dto.FunctionSignature);
                Assert.Equal(1, dto.SampleCount);
                Assert.Equal(1, dto.HiddenCount);
                Assert.Equal(2, dto.TestCases.Count);

                Assert.Equal(1, dto.TestCases[0].Order);
                Assert.False(dto.TestCases[0].IsHidden);
                Assert.Equal(sampleInput, dto.TestCases[0].Input);
                Assert.Equal(sampleExpected, dto.TestCases[0].ExpectedOutput);

                Assert.Equal(2, dto.TestCases[1].Order);
                Assert.True(dto.TestCases[1].IsHidden);
                Assert.Equal(hiddenInput, dto.TestCases[1].Input);
                Assert.Equal(hiddenExpected, dto.TestCases[1].ExpectedOutput);
            }
        }

        [Fact]
        public async Task GetProblemTestCasesAsync_DraftAndArchivedProblems_AreVisibleToAdmin()
        {
            string draftSlug = DatabaseFixture.Unique("adm-tc-draft-");
            string archivedSlug = DatabaseFixture.Unique("adm-tc-arch-");
            int draftId;
            int archivedId;

            using (var db = _fx.CreateContext())
            {
                Problem draft = CreateProblem("Draft Problem", draftSlug);
                Problem archived = CreateProblem("Archived Problem", archivedSlug);
                archived.AddTestCase("[1,2]\n3", "[0,1]", false, 1, Now);
                archived.AddTestCase("[2,3]\n5", "[0,1]", true, 2, Now);
                archived.Publish();
                archived.Archive();

                db.Problems.Add(draft);
                db.Problems.Add(archived);
                db.SaveChanges();
                draftId = draft.Id;
                archivedId = archived.Id;
            }

            using (ServiceProvider provider = BuildProvider())
            using (IServiceScope scope = provider.CreateScope())
            {
                var store = scope.ServiceProvider.GetRequiredService<IAdminTestCaseReadStore>();

                AdminProblemTestCasesDto draftDto = await store.GetProblemTestCasesAsync(draftId, CancellationToken.None);
                AdminProblemTestCasesDto archivedDto = await store.GetProblemTestCasesAsync(archivedId, CancellationToken.None);

                Assert.NotNull(draftDto);
                Assert.Equal(ProblemStatus.Draft, draftDto.ProblemStatus);
                Assert.Empty(draftDto.TestCases);
                Assert.Equal(0, draftDto.SampleCount);
                Assert.Equal(0, draftDto.HiddenCount);

                Assert.NotNull(archivedDto);
                Assert.Equal(ProblemStatus.Archived, archivedDto.ProblemStatus);
                Assert.Equal(2, archivedDto.TestCases.Count);
            }
        }

        [Fact]
        public async Task GetProblemTestCasesAsync_MissingProblem_ReturnsNull()
        {
            using (ServiceProvider provider = BuildProvider())
            using (IServiceScope scope = provider.CreateScope())
            {
                var store = scope.ServiceProvider.GetRequiredService<IAdminTestCaseReadStore>();
                AdminProblemTestCasesDto dto = await store.GetProblemTestCasesAsync(int.MaxValue - 7, CancellationToken.None);
                Assert.Null(dto);
            }
        }

        [Fact]
        public async Task Service_AddUpdateAndDelete_DeletesRowWithoutFkErrorAndEnforcesUniqueOrder()
        {
            string slug = DatabaseFixture.Unique("adm-tc-crud-");
            int problemId;

            using (var db = _fx.CreateContext())
            {
                Problem draft = CreateProblem("CRUD TestCases", slug);
                db.Problems.Add(draft);
                db.SaveChanges();
                problemId = draft.Id;
            }

            int firstId;
            int secondId;
            using (ServiceProvider provider = BuildProvider())
            using (IServiceScope scope = provider.CreateScope())
            {
                var service = scope.ServiceProvider.GetRequiredService<IAdminTestCaseService>();

                Result<int> add1 = await service.AddAsync(
                    problemId,
                    new SaveAdminTestCaseRequest(1, "[2,7,11,15]\n9", "[0,1]", isHidden: false),
                    CancellationToken.None);
                Assert.True(add1.IsSuccess);
                firstId = add1.Value;
                Assert.True(firstId > 0);

                Result<int> dupOrder = await service.AddAsync(
                    problemId,
                    new SaveAdminTestCaseRequest(1, "[3,3]\n6", "[0,1]", isHidden: true),
                    CancellationToken.None);
                Assert.True(dupOrder.IsFailure);
                Assert.Equal(DomainErrorCodes.TestCaseOrderDuplicate, dupOrder.Error.Code);

                Result<int> add2 = await service.AddAsync(
                    problemId,
                    new SaveAdminTestCaseRequest(2, "[3,3]\n6", "[0,1]", isHidden: true),
                    CancellationToken.None);
                Assert.True(add2.IsSuccess);
                secondId = add2.Value;

                Result update = await service.UpdateAsync(
                    problemId,
                    secondId,
                    new SaveAdminTestCaseRequest(5, "[3,2,4]\n6", "[1,2]", isHidden: true),
                    CancellationToken.None);
                Assert.True(update.IsSuccess);

                Result delete = await service.DeleteAsync(problemId, firstId, CancellationToken.None);
                Assert.True(delete.IsSuccess);
            }

            using (ServiceProvider provider = BuildProvider())
            using (IServiceScope scope = provider.CreateScope())
            {
                var queries = scope.ServiceProvider.GetRequiredService<IAdminTestCaseQueries>();
                Result<AdminProblemTestCasesDto> loaded = await queries.GetByProblemIdAsync(problemId, CancellationToken.None);

                Assert.True(loaded.IsSuccess);
                AdminTestCaseItemDto remaining = Assert.Single(loaded.Value.TestCases);
                Assert.Equal(secondId, remaining.Id);
                Assert.Equal(5, remaining.Order);
                Assert.Equal("[3,2,4]\n6", remaining.Input);
                Assert.Equal("[1,2]", remaining.ExpectedOutput);
                Assert.True(remaining.IsHidden);
            }
        }

        private ServiceProvider BuildProvider()
        {
            var services = new ServiceCollection();
            services.AddApplication();
            services.AddInfrastructure(_fx.Database.ConnectionString);
            services.AddScoped<ICurrentUser, AdminStubUser>();
            return services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
        }

        private static Problem CreateProblem(string title, string slug)
        {
            return Problem.Create(title, Slug.Create(slug), "Body", Difficulty.Easy, TwoSumSignature, 2000, 256, Now);
        }

        private sealed class AdminStubUser : ICurrentUser
        {
            public bool IsAuthenticated { get { return true; } }
            public int? UserId { get { return 1; } }
            public string UserName { get { return "admin"; } }
            public bool IsAdmin { get { return true; } }
        }
    }
}
