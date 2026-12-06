using System;
using System.Threading;
using System.Threading.Tasks;
using BRIK.Application;
using BRIK.Application.Abstractions;
using BRIK.Application.Admin;
using BRIK.Application.Common;
using BRIK.Application.Statistics;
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
    public sealed class EfAdminOverviewReadStoreTests
    {
        private static readonly DateTime TestNow = new DateTime(2026, 6, 1, 12, 0, 0, DateTimeKind.Utc);
        private readonly DatabaseFixture _fx;

        public EfAdminOverviewReadStoreTests(DatabaseFixture fx)
        {
            _fx = fx;
        }

        [Fact]
        public async Task DependencyInjection_ResolvesOverviewServicesAndPreservesAdminAccessService()
        {
            var clock = new MutableClock(TestNow);

            using (ServiceProvider adminProvider = BuildProvider(clock, new AdminStubUser()))
            using (IServiceScope scope = adminProvider.CreateScope())
            {
                var readStore = scope.ServiceProvider.GetRequiredService<IAdminOverviewReadStore>();
                var overviewQueries = scope.ServiceProvider.GetRequiredService<IAdminOverviewQueries>();
                var accessService = scope.ServiceProvider.GetRequiredService<IAdminAccessService>();

                Assert.IsType<EfAdminOverviewReadStore>(readStore);
                Assert.IsType<AdminOverviewQueries>(overviewQueries);
                Assert.IsType<AdminAccessService>(accessService);

                Result<AdminOverviewDto> overviewResult =
                    await overviewQueries.GetOverviewAsync(CancellationToken.None);
                Assert.True(overviewResult.IsSuccess);
                Assert.NotNull(overviewResult.Value);
                Assert.Equal(TestNow, overviewResult.Value.CheckedAtUtc);
                Assert.True(overviewResult.Value.DbLatencyMs >= 0);

                Result<SiteStatsDto> accessResult =
                    await accessService.GetOverviewAsync(CancellationToken.None);
                Assert.True(accessResult.IsSuccess);
                Assert.NotNull(accessResult.Value);
            }

            using (ServiceProvider regularProvider = BuildProvider(clock, new RegularStubUser()))
            using (IServiceScope scope = regularProvider.CreateScope())
            {
                var overviewQueries = scope.ServiceProvider.GetRequiredService<IAdminOverviewQueries>();
                var accessService = scope.ServiceProvider.GetRequiredService<IAdminAccessService>();

                Result<AdminOverviewDto> overviewResult =
                    await overviewQueries.GetOverviewAsync(CancellationToken.None);
                Assert.True(overviewResult.IsFailure);
                Assert.Equal(ErrorType.Forbidden, overviewResult.Error.Type);

                Result<SiteStatsDto> accessResult =
                    await accessService.GetOverviewAsync(CancellationToken.None);
                Assert.True(accessResult.IsFailure);
                Assert.Equal(ErrorType.Forbidden, accessResult.Error.Type);
            }
        }

        [Fact]
        public async Task GetOverviewAsync_AggregatesProblemsUsersLocksTagsAndSubmissionsAccurately()
        {
            var clock = new MutableClock(TestNow);
            DateTime boundaryTime = TestNow.AddMinutes(30);

            using (ServiceProvider provider = BuildProvider(clock, new AdminStubUser()))
            {
                AdminOverviewDto before;
                AdminOverviewDto beforeAtBoundary;

                using (IServiceScope scope = provider.CreateScope())
                {
                    var readStore = scope.ServiceProvider.GetRequiredService<IAdminOverviewReadStore>();
                    before = await readStore.GetOverviewAsync(CancellationToken.None);

                    clock.UtcNow = boundaryTime;
                    beforeAtBoundary = await readStore.GetOverviewAsync(CancellationToken.None);
                    clock.UtcNow = TestNow;
                }

                using (var db = _fx.CreateContext())
                {
                    Problem published = CreateProblem(DatabaseFixture.Unique("ovr-pub-"), ProblemStatus.Published);
                    Problem draft = CreateProblem(DatabaseFixture.Unique("ovr-drf-"), ProblemStatus.Draft);
                    Problem archived = CreateProblem(DatabaseFixture.Unique("ovr-arc-"), ProblemStatus.Archived);

                    db.Problems.Add(published);
                    db.Problems.Add(draft);
                    db.Problems.Add(archived);

                    User adminUser = DatabaseFixture.NewUser();
                    adminUser.ChangeRole(Role.Admin);

                    User regularUser = DatabaseFixture.NewUser();

                    User permanentlyLockedUser = DatabaseFixture.NewUser();
                    permanentlyLockedUser.Lock();

                    User activeTempLockedUser = DatabaseFixture.NewUser();
                    activeTempLockedUser.TemporaryLock(boundaryTime, TestNow);

                    User expiredTempLockedUser = DatabaseFixture.NewUser();
                    expiredTempLockedUser.TemporaryLock(TestNow.AddMinutes(-1), TestNow.AddMinutes(-10));

                    db.Users.Add(adminUser);
                    db.Users.Add(regularUser);
                    db.Users.Add(permanentlyLockedUser);
                    db.Users.Add(activeTempLockedUser);
                    db.Users.Add(expiredTempLockedUser);

                    Tag tag1 = Tag.Create(DatabaseFixture.Unique("OvrTag1-"), TestNow);
                    Tag tag2 = Tag.Create(DatabaseFixture.Unique("OvrTag2-"), TestNow);
                    db.Tags.Add(tag1);
                    db.Tags.Add(tag2);

                    db.SaveChanges();

                    // Submit kind: 2 Completed AC, 1 Completed WA, 1 Pending, 1 Running
                    db.Submissions.Add(CompletedSubmission(regularUser.Id, published.Id, SubmissionKind.Submit, Verdict.Accepted));
                    db.Submissions.Add(CompletedSubmission(regularUser.Id, published.Id, SubmissionKind.Submit, Verdict.Accepted));
                    db.Submissions.Add(CompletedSubmission(regularUser.Id, published.Id, SubmissionKind.Submit, Verdict.WrongAnswer));
                    db.Submissions.Add(Submission.Create(regularUser.Id, published.Id, Language.Python, SubmissionKind.Submit, "print(1)", TestNow));

                    Submission runningSubmit = Submission.Create(regularUser.Id, published.Id, Language.Cpp, SubmissionKind.Submit, "int main(){}", TestNow);
                    runningSubmit.StartJudging();
                    db.Submissions.Add(runningSubmit);

                    // Run kind: 1 Completed AC, 1 Completed WA, 1 Pending, 1 Running
                    // Excluded from TotalSubmitCount/CompletedSubmitCount/AcceptedSubmitCount,
                    // while Pending/Running rows are included in queue PendingCount/RunningCount.
                    db.Submissions.Add(CompletedSubmission(regularUser.Id, published.Id, SubmissionKind.Run, Verdict.Accepted));
                    db.Submissions.Add(CompletedSubmission(regularUser.Id, published.Id, SubmissionKind.Run, Verdict.WrongAnswer));
                    db.Submissions.Add(Submission.Create(regularUser.Id, published.Id, Language.Python, SubmissionKind.Run, "print(2)", TestNow));

                    Submission runningRun = Submission.Create(regularUser.Id, published.Id, Language.CSharp, SubmissionKind.Run, "class P{}", TestNow);
                    runningRun.StartJudging();
                    db.Submissions.Add(runningRun);

                    db.SaveChanges();
                }

                AdminOverviewDto after;
                AdminOverviewDto afterQueries;
                using (IServiceScope scope = provider.CreateScope())
                {
                    var readStore = scope.ServiceProvider.GetRequiredService<IAdminOverviewReadStore>();
                    var queries = scope.ServiceProvider.GetRequiredService<IAdminOverviewQueries>();

                    after = await readStore.GetOverviewAsync(CancellationToken.None);
                    Result<AdminOverviewDto> queriesResult =
                        await queries.GetOverviewAsync(CancellationToken.None);

                    Assert.True(queriesResult.IsSuccess);
                    afterQueries = queriesResult.Value;
                }

                Assert.Equal(before.TotalProblems + 3, after.TotalProblems);
                Assert.Equal(before.PublishedProblems + 1, after.PublishedProblems);
                Assert.Equal(before.DraftProblems + 1, after.DraftProblems);
                Assert.Equal(before.ArchivedProblems + 1, after.ArchivedProblems);

                Assert.Equal(before.TotalUsers + 5, after.TotalUsers);
                Assert.Equal(before.AdminUsers + 1, after.AdminUsers);
                Assert.Equal(before.LockedUsers + 2, after.LockedUsers);

                Assert.Equal(before.TotalTags + 2, after.TotalTags);

                Assert.Equal(before.TotalSubmitCount + 5, after.TotalSubmitCount);
                Assert.Equal(before.CompletedSubmitCount + 3, after.CompletedSubmitCount);
                Assert.Equal(before.AcceptedSubmitCount + 2, after.AcceptedSubmitCount);

                int expectedAcceptanceRate = after.CompletedSubmitCount > 0
                    ? (int)Math.Round((double)after.AcceptedSubmitCount / after.CompletedSubmitCount * 100, MidpointRounding.AwayFromZero)
                    : 0;
                Assert.Equal(expectedAcceptanceRate, after.AcceptanceRatePercent);

                Assert.Equal(before.PendingCount + 2, after.PendingCount);
                Assert.Equal(before.RunningCount + 2, after.RunningCount);
                Assert.True(after.DbLatencyMs >= 0);
                Assert.Equal(TestNow, after.CheckedAtUtc);

                Assert.Equal(after.TotalProblems, afterQueries.TotalProblems);
                Assert.Equal(after.TotalUsers, afterQueries.TotalUsers);
                Assert.Equal(after.LockedUsers, afterQueries.LockedUsers);
                Assert.Equal(after.TotalTags, afterQueries.TotalTags);
                Assert.Equal(after.TotalSubmitCount, afterQueries.TotalSubmitCount);
                Assert.Equal(after.CompletedSubmitCount, afterQueries.CompletedSubmitCount);
                Assert.Equal(after.AcceptedSubmitCount, afterQueries.AcceptedSubmitCount);
                Assert.Equal(after.AcceptanceRatePercent, afterQueries.AcceptanceRatePercent);
                Assert.Equal(after.PendingCount, afterQueries.PendingCount);
                Assert.Equal(after.RunningCount, afterQueries.RunningCount);

                // At exact LockedUntil boundary (LockedUntil == UtcNow), temporary lock is no longer counted.
                clock.UtcNow = boundaryTime;
                using (IServiceScope scope = provider.CreateScope())
                {
                    var readStore = scope.ServiceProvider.GetRequiredService<IAdminOverviewReadStore>();
                    AdminOverviewDto afterAtBoundary = await readStore.GetOverviewAsync(CancellationToken.None);

                    Assert.Equal(beforeAtBoundary.LockedUsers + 1, afterAtBoundary.LockedUsers);
                    Assert.Equal(boundaryTime, afterAtBoundary.CheckedAtUtc);
                }
            }
        }

        private ServiceProvider BuildProvider(IClock clock, ICurrentUser currentUser)
        {
            var services = new ServiceCollection();
            services.AddApplication();
            services.AddInfrastructure(_fx.Database.ConnectionString);
            services.AddSingleton<IClock>(clock);
            services.AddScoped<ICurrentUser>(_ => currentUser);
            return services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
        }

        private static Problem CreateProblem(string slug, ProblemStatus status)
        {
            Problem problem = Problem.Create(
                "Title " + slug,
                Slug.Create(slug),
                "Description",
                Difficulty.Easy,
                "{\"name\":\"solve\",\"params\":[{\"name\":\"x\",\"type\":\"int\"}],\"returns\":\"int\"}",
                2000,
                256,
                TestNow);
            problem.AddTestCase("1", "1", false, 1, TestNow);
            problem.AddTestCase("2", "2", true, 2, TestNow);
            if (status == ProblemStatus.Published)
            {
                problem.Publish();
            }
            else if (status == ProblemStatus.Archived)
            {
                problem.Publish();
                problem.Archive();
            }
            return problem;
        }

        private static Submission CompletedSubmission(int userId, int problemId, SubmissionKind kind, Verdict verdict)
        {
            Submission submission = Submission.Create(userId, problemId, Language.CSharp, kind, "code", TestNow);
            submission.StartJudging();
            if (verdict == Verdict.Accepted)
            {
                submission.Complete(Verdict.Accepted, 2, 2, 10, null, null, TestNow);
            }
            else
            {
                submission.Complete(verdict, 1, 2, 10, 1, null, TestNow);
            }
            return submission;
        }

        private sealed class MutableClock : IClock
        {
            public MutableClock(DateTime utcNow)
            {
                UtcNow = utcNow;
            }

            public DateTime UtcNow { get; set; }
        }

        private sealed class AdminStubUser : ICurrentUser
        {
            public bool IsAuthenticated { get { return true; } }
            public int? UserId { get { return 1; } }
            public string UserName { get { return "admin"; } }
            public bool IsAdmin { get { return true; } }
        }

        private sealed class RegularStubUser : ICurrentUser
        {
            public bool IsAuthenticated { get { return true; } }
            public int? UserId { get { return 2; } }
            public string UserName { get { return "alice"; } }
            public bool IsAdmin { get { return false; } }
        }
    }
}
