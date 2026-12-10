using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using BRIK.Application;
using BRIK.Application.Abstractions;
using BRIK.Application.Admin;
using BRIK.Application.Common;
using BRIK.Application.Problems;
using BRIK.Domain.Common;
using BRIK.Domain.Entities;
using BRIK.Domain.Enums;
using BRIK.Domain.ValueObjects;
using BRIK.Infrastructure;
using BRIK.Infrastructure.Persistence.ReadStores;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace BRIK.Tests.Infrastructure.Persistence
{
    [Collection(DatabaseCollection.Name)]
    [Trait("Category", "Database")]
    public sealed class EfAdminProblemReadStoreTests
    {
        private const string TwoSumSignature =
            "{\"name\":\"twoSum\",\"params\":[{\"name\":\"nums\",\"type\":\"int[]\"},{\"name\":\"target\",\"type\":\"int\"}],\"returns\":\"int[]\"}";

        private const string SingleIntSignature =
            "{\"name\":\"solve\",\"params\":[{\"name\":\"x\",\"type\":\"int\"}],\"returns\":\"int\"}";

        private static readonly DateTime Now = DatabaseFixture.Now;
        private readonly DatabaseFixture _fx;

        public EfAdminProblemReadStoreTests(DatabaseFixture fx)
        {
            _fx = fx;
        }

        [Fact]
        public async Task GetProblemsAsync_IncludesDraftPublishedAndArchivedWithTestCounts()
        {
            string draftSlug = DatabaseFixture.Unique("adm-draft-");
            string pubSlug = DatabaseFixture.Unique("adm-pub-");
            string archSlug = DatabaseFixture.Unique("adm-arch-");

            using (var db = _fx.CreateContext())
            {
                Problem draft = CreateProblem("Draft Problem", draftSlug, ProblemStatus.Draft);
                draft.AddTestCase("[1]\n1", "[0]", false, 1, Now);

                Problem published = CreateProblem("Published Problem", pubSlug, ProblemStatus.Published);
                published.AddTestCase("[2,7]\n9", "[0,1]", false, 1, Now);
                published.AddTestCase("[3,3]\n6", "[0,1]", true, 2, Now);
                published.AddTestCase("[1,2]\n3", "[0,1]", true, 3, Now);
                published.Publish();

                Problem archived = CreateProblem("Archived Problem", archSlug, ProblemStatus.Archived);
                archived.AddTestCase("[1]\n1", "[0]", false, 1, Now);
                archived.AddTestCase("[2]\n2", "[0]", true, 2, Now);
                archived.Publish();
                archived.Archive();

                db.Problems.Add(draft);
                db.Problems.Add(published);
                db.Problems.Add(archived);
                db.SaveChanges();
            }

            using (ServiceProvider provider = BuildProvider())
            using (IServiceScope scope = provider.CreateScope())
            {
                var readStore = scope.ServiceProvider.GetRequiredService<IAdminProblemReadStore>();
                IReadOnlyList<AdminProblemListItemDto> items = await readStore.GetProblemsAsync(CancellationToken.None);

                AdminProblemListItemDto d = items.Single(x => x.Slug == draftSlug);
                AdminProblemListItemDto p = items.Single(x => x.Slug == pubSlug);
                AdminProblemListItemDto a = items.Single(x => x.Slug == archSlug);

                Assert.Equal(ProblemStatus.Draft, d.Status);
                Assert.Equal(1, d.SampleTestCount);
                Assert.Equal(0, d.HiddenTestCount);

                Assert.Equal(ProblemStatus.Published, p.Status);
                Assert.Equal(1, p.SampleTestCount);
                Assert.Equal(2, p.HiddenTestCount);

                Assert.Equal(ProblemStatus.Archived, a.Status);
                Assert.Equal(1, a.SampleTestCount);
                Assert.Equal(1, a.HiddenTestCount);
            }
        }

        [Fact]
        public async Task GetForEditAsync_LoadsProblemAndSelectedTags_AndReturnsNullWhenMissing()
        {
            int problemId;
            int tagAId;
            int tagBId;
            string slug = DatabaseFixture.Unique("adm-edit-");

            using (var db = _fx.CreateContext())
            {
                Tag tagA = Tag.Create(DatabaseFixture.Unique("TagA-"), Now);
                Tag tagB = Tag.Create(DatabaseFixture.Unique("TagB-"), Now);
                db.Tags.Add(tagA);
                db.Tags.Add(tagB);
                db.SaveChanges();
                tagAId = tagA.Id;
                tagBId = tagB.Id;

                Problem problem = Problem.Create(
                    "Edit Target",
                    Slug.Create(slug),
                    "Markdown statement",
                    Difficulty.Hard,
                    TwoSumSignature,
                    3500,
                    512,
                    Now);
                problem.SetTags(new[] { tagA, tagB });
                db.Problems.Add(problem);
                db.SaveChanges();
                problemId = problem.Id;
            }

            using (ServiceProvider provider = BuildProvider())
            using (IServiceScope scope = provider.CreateScope())
            {
                var readStore = scope.ServiceProvider.GetRequiredService<IAdminProblemReadStore>();

                AdminProblemEditDto dto = await readStore.GetForEditAsync(problemId, CancellationToken.None);
                AdminProblemEditDto missing = await readStore.GetForEditAsync(999999, CancellationToken.None);

                Assert.NotNull(dto);
                Assert.Null(missing);
                Assert.Equal(problemId, dto.Id);
                Assert.Equal("Edit Target", dto.Title);
                Assert.Equal(slug, dto.Slug);
                Assert.Equal(Difficulty.Hard, dto.Difficulty);
                Assert.Equal(3500, dto.TimeLimitMs);
                Assert.Equal(512, dto.MemoryLimitMb);
                Assert.Equal(ProblemStatus.Draft, dto.Status);
                Assert.Equal(2, dto.SelectedTagIds.Count);
                Assert.Contains(tagAId, dto.SelectedTagIds);
                Assert.Contains(tagBId, dto.SelectedTagIds);
            }
        }

        [Fact]
        public async Task AdminProblemService_EndToEndWithDatabase_EnforcesSlugUniquenessAndQ31()
        {
            int tagId;
            string slug1 = DatabaseFixture.Unique("adm-e2e-1-");
            string slug2 = DatabaseFixture.Unique("adm-e2e-2-");

            using (var db = _fx.CreateContext())
            {
                Tag tag = Tag.Create(DatabaseFixture.Unique("TagE2E-"), Now);
                db.Tags.Add(tag);
                db.SaveChanges();
                tagId = tag.Id;
            }

            int createdId;
            using (ServiceProvider provider = BuildProvider())
            using (IServiceScope scope = provider.CreateScope())
            {
                var service = scope.ServiceProvider.GetRequiredService<IAdminProblemService>();

                Result<int> createResult = await service.CreateAsync(
                    new SaveAdminProblemRequest(
                        "DB Problem",
                        slug1,
                        "Statement <script>alert(1)</script>",
                        Difficulty.Medium,
                        TwoSumSignature,
                        null,
                        null,
                        new[] { tagId }),
                    CancellationToken.None);

                Assert.True(createResult.IsSuccess);
                createdId = createResult.Value;
                Assert.True(createdId > 0);

                Result<int> dupResult = await service.CreateAsync(
                    new SaveAdminProblemRequest("Other", slug1.ToUpperInvariant(), "Desc", Difficulty.Easy, TwoSumSignature, 2000, 256, null),
                    CancellationToken.None);
                Assert.True(dupResult.IsFailure);
                Assert.Equal(AdminProblemErrorCodes.SlugDuplicate, dupResult.Error.Code);
            }

            // Add test cases directly in DB, then verify the signature-change guard blocks breaking changes while permitting valid update.
            using (var db = _fx.CreateContext())
            {
                Problem p = db.Problems.Find(createdId);
                p.AddTestCase("[2,7]\n9", "[0,1]", false, 1, Now);
                db.SaveChanges();
            }

            using (ServiceProvider provider = BuildProvider())
            using (IServiceScope scope = provider.CreateScope())
            {
                var service = scope.ServiceProvider.GetRequiredService<IAdminProblemService>();

                Result incompatible = await service.UpdateAsync(
                    createdId,
                    new SaveAdminProblemRequest("DB Problem", slug2, "Updated", Difficulty.Hard, SingleIntSignature, 2500, 256, new[] { tagId }),
                    CancellationToken.None);
                Assert.True(incompatible.IsFailure);
                Assert.Equal(AdminProblemErrorCodes.SignatureIncompatibleWithTests, incompatible.Error.Code);

                Result compatible = await service.UpdateAsync(
                    createdId,
                    new SaveAdminProblemRequest("DB Problem Renamed", slug2, "Updated", Difficulty.Hard, TwoSumSignature, 2500, 256, new[] { tagId }),
                    CancellationToken.None);
                Assert.True(compatible.IsSuccess);
            }
        }

        [Fact]
        public async Task AdminProblemService_PublishAndArchive_EndToEndWithDatabase_UpdatesPublicAndAdminVisibility()
        {
            string uniqueTitle = "Lifecycle " + DatabaseFixture.Unique("pub-");
            string slug = DatabaseFixture.Unique("adm-life-");
            int problemId;

            using (ServiceProvider adminProvider = BuildProvider())
            using (IServiceScope scope = adminProvider.CreateScope())
            {
                var problemService = scope.ServiceProvider.GetRequiredService<IAdminProblemService>();
                var testCaseService = scope.ServiceProvider.GetRequiredService<IAdminTestCaseService>();

                Result<int> createResult = await problemService.CreateAsync(
                    new SaveAdminProblemRequest(
                        uniqueTitle,
                        slug,
                        "Lifecycle statement",
                        Difficulty.Easy,
                        TwoSumSignature,
                        2000,
                        256,
                        null),
                    CancellationToken.None);
                Assert.True(createResult.IsSuccess);
                problemId = createResult.Value;

                Result<int> sampleResult = await testCaseService.AddAsync(
                    problemId,
                    new SaveAdminTestCaseRequest(1, "[2,7,11,15]\n9", "[0,1]", isHidden: false),
                    CancellationToken.None);
                Assert.True(sampleResult.IsSuccess);

                Result<int> hiddenResult = await testCaseService.AddAsync(
                    problemId,
                    new SaveAdminTestCaseRequest(2, "[3,2,4]\n6", "[1,2]", isHidden: true),
                    CancellationToken.None);
                Assert.True(hiddenResult.IsSuccess);
            }

            // Draft: hidden from public SearchAsync, visible in Admin GetProblemsAsync.
            await AssertNotVisibleInPublicSearchAsync(uniqueTitle);
            await AssertAdminListStatusAsync(problemId, ProblemStatus.Draft, expectedSamples: 1, expectedHidden: 1);

            // Publish Draft -> Published.
            using (ServiceProvider adminProvider = BuildProvider())
            using (IServiceScope scope = adminProvider.CreateScope())
            {
                var problemService = scope.ServiceProvider.GetRequiredService<IAdminProblemService>();
                Result publishResult = await problemService.PublishAsync(problemId, CancellationToken.None);
                Assert.True(publishResult.IsSuccess);
            }

            // Published: appears in IProblemQueries.SearchAsync and IAdminProblemQueries.GetProblemsAsync.
            await AssertVisibleInPublicSearchAsync(uniqueTitle, problemId, slug);
            await AssertAdminListStatusAsync(problemId, ProblemStatus.Published, expectedSamples: 1, expectedHidden: 1);

            // Archive Published -> Archived (terminal).
            using (ServiceProvider adminProvider = BuildProvider())
            using (IServiceScope scope = adminProvider.CreateScope())
            {
                var problemService = scope.ServiceProvider.GetRequiredService<IAdminProblemService>();
                Result archiveResult = await problemService.ArchiveAsync(problemId, CancellationToken.None);
                Assert.True(archiveResult.IsSuccess);

                Result republishResult = await problemService.PublishAsync(problemId, CancellationToken.None);
                Assert.True(republishResult.IsFailure);
                Assert.Equal(DomainErrorCodes.ProblemInvalidTransition, republishResult.Error.Code);
            }

            // Archived: removed from IProblemQueries.SearchAsync, still visible on IAdminProblemQueries.GetProblemsAsync.
            await AssertNotVisibleInPublicSearchAsync(uniqueTitle);
            await AssertAdminListStatusAsync(problemId, ProblemStatus.Archived, expectedSamples: 1, expectedHidden: 1);
        }

        private async Task AssertVisibleInPublicSearchAsync(string uniqueTitle, int expectedProblemId, string expectedSlug)
        {
            PagedResult<ProblemListItemDto> result = await SearchPublicByTitleAsync(uniqueTitle);

            Assert.Equal(1, result.Total);
            ProblemListItemDto item = Assert.Single(result.Items);
            Assert.Equal(expectedProblemId, item.Id);
            Assert.Equal(expectedSlug, item.Slug);
            Assert.Equal(uniqueTitle, item.Title);
        }

        private async Task AssertNotVisibleInPublicSearchAsync(string uniqueTitle)
        {
            PagedResult<ProblemListItemDto> result = await SearchPublicByTitleAsync(uniqueTitle);

            Assert.Equal(0, result.Total);
            Assert.Empty(result.Items);
        }

        private async Task<PagedResult<ProblemListItemDto>> SearchPublicByTitleAsync(string uniqueTitle)
        {
            using (ServiceProvider publicProvider = BuildProvider(new GuestStubUser()))
            using (IServiceScope scope = publicProvider.CreateScope())
            {
                var problemQueries = scope.ServiceProvider.GetRequiredService<IProblemQueries>();
                return await problemQueries.SearchAsync(
                    new ProblemFilter(null, null, uniqueTitle), 0, 10, CancellationToken.None);
            }
        }

        private async Task AssertAdminListStatusAsync(
            int problemId,
            ProblemStatus expectedStatus,
            int expectedSamples,
            int expectedHidden)
        {
            using (ServiceProvider adminProvider = BuildProvider())
            using (IServiceScope scope = adminProvider.CreateScope())
            {
                var adminQueries = scope.ServiceProvider.GetRequiredService<IAdminProblemQueries>();
                Result<IReadOnlyList<AdminProblemListItemDto>> adminList =
                    await adminQueries.GetProblemsAsync(CancellationToken.None);

                Assert.True(adminList.IsSuccess);
                AdminProblemListItemDto item = adminList.Value.Single(x => x.Id == problemId);
                Assert.Equal(expectedStatus, item.Status);
                Assert.Equal(expectedSamples, item.SampleTestCount);
                Assert.Equal(expectedHidden, item.HiddenTestCount);
            }
        }

        private ServiceProvider BuildProvider(ICurrentUser currentUser = null)
        {
            var services = new ServiceCollection();
            services.AddApplication();
            services.AddInfrastructure(_fx.Database.ConnectionString);
            services.AddProblemReadStore();
            services.AddProblemQueries();
            services.AddScoped<ICurrentUser>(_ => currentUser ?? new AdminStubUser());
            return services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
        }

        private static Problem CreateProblem(string title, string slug, ProblemStatus _)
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

        private sealed class GuestStubUser : ICurrentUser
        {
            public bool IsAuthenticated { get { return false; } }
            public int? UserId { get { return null; } }
            public string UserName { get { return null; } }
            public bool IsAdmin { get { return false; } }
        }
    }
}
