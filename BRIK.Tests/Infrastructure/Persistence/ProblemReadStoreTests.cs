using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Abstractions;
using BRIK.Application.Problems;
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
    public class ProblemReadStoreTests
    {
        private static readonly DateTime Now = DatabaseFixture.Now;
        private static readonly CancellationToken Ct = CancellationToken.None;
        private readonly DatabaseFixture _fx;

        public ProblemReadStoreTests(DatabaseFixture fx)
        {
            _fx = fx;
        }

        private sealed class StubCurrentUser : ICurrentUser
        {
            public bool IsAuthenticated { get; set; }
            public int? UserId { get; set; }
            public string UserName { get; set; }
            public bool IsAdmin { get; set; }
        }

        private ServiceProvider BuildProvider(StubCurrentUser currentUser = null)
        {
            var services = new ServiceCollection();
            services.AddInfrastructure(_fx.Database.ConnectionString);
            services.AddProblemReadStore();
            services.AddProblemQueries();
            services.AddScoped<ICurrentUser>(_ => currentUser ?? new StubCurrentUser());
            return services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
        }

        private Tag CreateAndSaveTag(string name)
        {
            using (var db = _fx.CreateContext())
            {
                var tag = Tag.Create(name, Now);
                db.Tags.Add(tag);
                db.SaveChanges();
                return tag;
            }
        }

        private int CreateAndSaveProblem(
            string title,
            string slug,
            Difficulty difficulty,
            ProblemStatus targetStatus,
            IEnumerable<Tag> tags = null,
            Action<Problem> addTests = null)
        {
            using (var db = _fx.CreateContext())
            {
                var problem = Problem.Create(
                    title,
                    Slug.Create(slug),
                    "Statement for " + title,
                    difficulty,
                    "{\"name\":\"solve\",\"params\":[{\"name\":\"x\",\"type\":\"int\"}],\"returns\":\"int\"}",
                    2000,
                    256,
                    Now);

                if (addTests != null)
                {
                    addTests(problem);
                }
                else
                {
                    problem.AddTestCase("1", "1", false, 1, Now);
                    problem.AddTestCase("2", "2", true, 2, Now);
                }

                if (tags != null)
                {
                    foreach (var tag in tags)
                    {
                        db.Tags.Attach(tag);
                        problem.AddTag(tag);
                    }
                }

                if (targetStatus == ProblemStatus.Published)
                {
                    problem.Publish();
                }
                else if (targetStatus == ProblemStatus.Archived)
                {
                    problem.Publish();
                    problem.Archive();
                }

                db.Problems.Add(problem);
                db.SaveChanges();
                return problem.Id;
            }
        }

        private int SaveSubmission(int userId, int problemId, SubmissionKind kind, Verdict verdict)
        {
            using (var db = _fx.CreateContext())
            {
                var sub = Submission.Create(userId, problemId, Language.Python, kind, "print(1)", Now);
                sub.StartJudging();
                sub.Complete(verdict, verdict == Verdict.Accepted ? 1 : 0, 1, 20, null, null, Now);
                db.Submissions.Add(sub);
                db.SaveChanges();
                return sub.Id;
            }
        }

        [Fact]
        public void Search_FiltersByDifficultyTagAndSearch_AndExcludesUnpublished()
        {
            var prefix = DatabaseFixture.Unique("QFilter_");
            var tagA = CreateAndSaveTag(DatabaseFixture.Unique("TagA_"));
            var tagB = CreateAndSaveTag(DatabaseFixture.Unique("TagB_"));

            var idEasyA = CreateAndSaveProblem(prefix + "Alpha", DatabaseFixture.Unique("p-"), Difficulty.Easy, ProblemStatus.Published, new[] { tagA });
            var idMedAB = CreateAndSaveProblem(prefix + "Beta", DatabaseFixture.Unique("p-"), Difficulty.Medium, ProblemStatus.Published, new[] { tagA, tagB });
            var idEasyB = CreateAndSaveProblem(prefix + "Gamma", DatabaseFixture.Unique("p-"), Difficulty.Easy, ProblemStatus.Published, new[] { tagB });
            CreateAndSaveProblem(prefix + "Draft", DatabaseFixture.Unique("p-"), Difficulty.Easy, ProblemStatus.Draft, new[] { tagA });
            CreateAndSaveProblem(prefix + "Archived", DatabaseFixture.Unique("p-"), Difficulty.Easy, ProblemStatus.Archived, new[] { tagA });

            using (var provider = BuildProvider())
            using (var scope = provider.CreateScope())
            {
                var store = scope.ServiceProvider.GetRequiredService<IProblemReadStore>();

                var allMatching = store.Search(new ProblemFilter(null, null, prefix), 0, 20, null);
                Assert.Equal(3, allMatching.Total);
                Assert.Equal(new[] { idEasyA, idMedAB, idEasyB }, allMatching.Items.Select(x => x.Id).OrderBy(x => x).ToArray());

                var easyOnly = store.Search(new ProblemFilter(Difficulty.Easy, null, prefix), 0, 20, null);
                Assert.Equal(2, easyOnly.Total);
                Assert.Equal(new[] { idEasyA, idEasyB }, easyOnly.Items.Select(x => x.Id).OrderBy(x => x).ToArray());

                var tagAOnly = store.Search(new ProblemFilter(null, tagA.Name, prefix), 0, 20, null);
                Assert.Equal(2, tagAOnly.Total);
                Assert.Equal(new[] { idEasyA, idMedAB }, tagAOnly.Items.Select(x => x.Id).OrderBy(x => x).ToArray());

                var combined = store.Search(new ProblemFilter(Difficulty.Easy, tagA.Name, prefix), 0, 20, null);
                Assert.Equal(1, combined.Total);
                Assert.Equal(idEasyA, combined.Items[0].Id);
                Assert.Equal(new[] { tagA.Name }, combined.Items[0].Tags);
            }
        }

        [Fact]
        public async Task SearchAsync_PaginatesCorrectly()
        {
            var prefix = DatabaseFixture.Unique("QPage_");
            var createdIds = new List<int>();
            for (var i = 0; i < 5; i++)
            {
                createdIds.Add(CreateAndSaveProblem(prefix + i, DatabaseFixture.Unique("pg-"), Difficulty.Easy, ProblemStatus.Published));
            }

            using (var provider = BuildProvider())
            using (var scope = provider.CreateScope())
            {
                var store = scope.ServiceProvider.GetRequiredService<IProblemReadStore>();
                var filter = new ProblemFilter(null, null, prefix);

                var page1 = await store.SearchAsync(filter, 0, 2, null, Ct);
                var page2 = await store.SearchAsync(filter, 2, 2, null, Ct);
                var page3 = await store.SearchAsync(filter, 4, 2, null, Ct);
                var beyond = await store.SearchAsync(filter, 10, 2, null, Ct);

                Assert.Equal(5, page1.Total);
                Assert.Equal(2, page1.Items.Count);
                Assert.Equal(5, page2.Total);
                Assert.Equal(2, page2.Items.Count);
                Assert.Equal(5, page3.Total);
                Assert.Single(page3.Items);
                Assert.Equal(5, beyond.Total);
                Assert.Empty(beyond.Items);

                var allReturnedIds = page1.Items.Concat(page2.Items).Concat(page3.Items).Select(x => x.Id).ToList();
                Assert.Equal(createdIds, allReturnedIds);
            }
        }

        [Fact]
        public async Task SearchAsync_ComputesSolvedAttemptedAndAcceptanceRate_ExcludingRuns()
        {
            var prefix = DatabaseFixture.Unique("QStats_");
            var aliceId = _fx.SaveUser(DatabaseFixture.NewUser());
            var bobId = _fx.SaveUser(DatabaseFixture.NewUser());

            var pSolved = CreateAndSaveProblem(prefix + "Solved", DatabaseFixture.Unique("st-"), Difficulty.Easy, ProblemStatus.Published);
            var pAttempted = CreateAndSaveProblem(prefix + "Attempted", DatabaseFixture.Unique("st-"), Difficulty.Medium, ProblemStatus.Published);
            var pRunOnly = CreateAndSaveProblem(prefix + "RunOnly", DatabaseFixture.Unique("st-"), Difficulty.Hard, ProblemStatus.Published);

            // pSolved: 2 Accepted Submits, 1 WrongAnswer Submit, 1 WrongAnswer Run -> 2/3 AC rate
            SaveSubmission(aliceId, pSolved, SubmissionKind.Submit, Verdict.Accepted);
            SaveSubmission(bobId, pSolved, SubmissionKind.Submit, Verdict.WrongAnswer);
            SaveSubmission(bobId, pSolved, SubmissionKind.Submit, Verdict.Accepted);
            SaveSubmission(aliceId, pSolved, SubmissionKind.Run, Verdict.WrongAnswer);

            // pAttempted: alice has 1 WrongAnswer Submit -> IsAttempted = true, AcceptanceRate = 0
            SaveSubmission(aliceId, pAttempted, SubmissionKind.Submit, Verdict.WrongAnswer);

            // pRunOnly: alice only has a Run submission -> neither Solved nor Attempted, AcceptanceRate = 0
            SaveSubmission(aliceId, pRunOnly, SubmissionKind.Run, Verdict.Accepted);

            using (var provider = BuildProvider())
            using (var scope = provider.CreateScope())
            {
                var store = scope.ServiceProvider.GetRequiredService<IProblemReadStore>();
                var filter = new ProblemFilter(null, null, prefix);

                var forAlice = await store.SearchAsync(filter, 0, 20, aliceId, Ct);
                Assert.Equal(3, forAlice.Total);

                var itemSolved = forAlice.Items.Single(x => x.Id == pSolved);
                Assert.True(itemSolved.IsSolved);
                Assert.False(itemSolved.IsAttempted);
                Assert.InRange(itemSolved.AcceptanceRate, 0.666, 0.667);

                var itemAttempted = forAlice.Items.Single(x => x.Id == pAttempted);
                Assert.False(itemAttempted.IsSolved);
                Assert.True(itemAttempted.IsAttempted);
                Assert.Equal(0.0, itemAttempted.AcceptanceRate);

                var itemRunOnly = forAlice.Items.Single(x => x.Id == pRunOnly);
                Assert.False(itemRunOnly.IsSolved);
                Assert.False(itemRunOnly.IsAttempted);
                Assert.Equal(0.0, itemRunOnly.AcceptanceRate);

                var forGuest = await store.SearchAsync(filter, 0, 20, null, Ct);
                Assert.All(forGuest.Items, item =>
                {
                    Assert.False(item.IsSolved);
                    Assert.False(item.IsAttempted);
                });
                Assert.InRange(forGuest.Items.Single(x => x.Id == pSolved).AcceptanceRate, 0.666, 0.667);

                var onlySolved = await store.SearchAsync(new ProblemFilter(null, null, prefix, ProblemProgressFilter.Solved), 0, 20, aliceId, Ct);
                Assert.Equal(new[] { pSolved }, onlySolved.Items.Select(x => x.Id).ToArray());

                var onlyAttempted = await store.SearchAsync(new ProblemFilter(null, null, prefix, ProblemProgressFilter.Attempted), 0, 20, aliceId, Ct);
                Assert.Equal(new[] { pAttempted }, onlyAttempted.Items.Select(x => x.Id).ToArray());

                var onlyNone = await store.SearchAsync(new ProblemFilter(null, null, prefix, ProblemProgressFilter.None), 0, 20, aliceId, Ct);
                Assert.Equal(new[] { pRunOnly }, onlyNone.Items.Select(x => x.Id).ToArray());

                var guestSolved = await store.SearchAsync(new ProblemFilter(null, null, prefix, ProblemProgressFilter.Solved), 0, 20, null, Ct);
                Assert.Equal(0, guestSolved.Total);
            }
        }

        [Fact]
        public async Task GetDetailBySlugAsync_ReturnsOrderedSampleTestsOnly_AndNeverLeaksHiddenTests()
        {
            const string hiddenMarkerIn = "HIDDEN_MARKER_123";
            const string hiddenMarkerOut = "HIDDEN_OUT_456";
            var slug = DatabaseFixture.Unique("detail-");
            var tag = CreateAndSaveTag(DatabaseFixture.Unique("DetailTag_"));

            var problemId = CreateAndSaveProblem(
                "Detail Problem " + slug,
                slug,
                Difficulty.Hard,
                ProblemStatus.Published,
                new[] { tag },
                p =>
                {
                    p.AddTestCase("sample-in-3", "sample-out-3", false, 3, Now);
                    p.AddTestCase(hiddenMarkerIn, hiddenMarkerOut, true, 2, Now);
                    p.AddTestCase("sample-in-1", "sample-out-1", false, 1, Now);
                    p.AddTestCase("HIDDEN_MARKER_999", "HIDDEN_OUT_999", true, 4, Now);
                });

            using (var provider = BuildProvider())
            using (var scope = provider.CreateScope())
            {
                var store = scope.ServiceProvider.GetRequiredService<IProblemReadStore>();

                var detail = await store.GetDetailBySlugAsync(slug, includeUnpublished: false, Ct);

                Assert.NotNull(detail);
                Assert.Equal(problemId, detail.Id);
                Assert.Equal(slug, detail.Slug);
                Assert.Equal(Difficulty.Hard, detail.Difficulty);
                Assert.Equal(new[] { tag.Name }, detail.Tags);

                Assert.Equal(2, detail.SampleTests.Count);
                Assert.Equal(new[] { 1, 3 }, detail.SampleTests.Select(t => t.Order).ToArray());
                Assert.Equal("sample-in-1", detail.SampleTests[0].Input);
                Assert.Equal("sample-out-1", detail.SampleTests[0].ExpectedOutput);
                Assert.Equal("sample-in-3", detail.SampleTests[1].Input);
                Assert.Equal("sample-out-3", detail.SampleTests[1].ExpectedOutput);

                foreach (var sample in detail.SampleTests)
                {
                    Assert.DoesNotContain(hiddenMarkerIn, sample.Input);
                    Assert.DoesNotContain(hiddenMarkerOut, sample.ExpectedOutput);
                    Assert.DoesNotContain("HIDDEN_MARKER_999", sample.Input);
                    Assert.DoesNotContain("HIDDEN_OUT_999", sample.ExpectedOutput);
                }
            }
        }

        [Fact]
        public async Task ProblemQueries_EndToEnd_EnforcesVisibilityAndNeverLeaksHiddenTests()
        {
            var draftSlug = DatabaseFixture.Unique("draft-");
            var archivedSlug = DatabaseFixture.Unique("arch-");

            CreateAndSaveProblem(
                "Draft " + draftSlug,
                draftSlug,
                Difficulty.Easy,
                ProblemStatus.Draft,
                null,
                p =>
                {
                    p.AddTestCase("pub-in", "pub-out", false, 1, Now);
                    p.AddTestCase("SECRET_DRAFT_TEST", "SECRET_OUT", true, 2, Now);
                });

            CreateAndSaveProblem("Archived " + archivedSlug, archivedSlug, Difficulty.Medium, ProblemStatus.Archived);

            var guestUser = new StubCurrentUser { IsAuthenticated = false, IsAdmin = false };
            using (var guestProvider = BuildProvider(guestUser))
            using (var guestScope = guestProvider.CreateScope())
            {
                var queries = guestScope.ServiceProvider.GetRequiredService<IProblemQueries>();

                Assert.True((await queries.GetBySlugAsync(draftSlug, Ct)).IsFailure);
                Assert.True((await queries.GetBySlugAsync(archivedSlug, Ct)).IsFailure);
            }

            var adminUser = new StubCurrentUser { IsAuthenticated = true, UserId = 1, UserName = "admin", IsAdmin = true };
            using (var adminProvider = BuildProvider(adminUser))
            using (var adminScope = adminProvider.CreateScope())
            {
                var queries = adminScope.ServiceProvider.GetRequiredService<IProblemQueries>();

                var draftResult = await queries.GetBySlugAsync(draftSlug, Ct);
                Assert.True(draftResult.IsSuccess);
                Assert.Single(draftResult.Value.SampleTests);
                Assert.Equal("pub-in", draftResult.Value.SampleTests[0].Input);
                Assert.DoesNotContain("SECRET_DRAFT_TEST", draftResult.Value.SampleTests[0].Input);
            }
        }
    }
}
