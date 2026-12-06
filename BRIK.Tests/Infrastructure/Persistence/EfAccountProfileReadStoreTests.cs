using System;
using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Abstractions;
using BRIK.Application.Accounts;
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
    public sealed class EfAccountProfileReadStoreTests
    {
        private static readonly DateTime Now = DatabaseFixture.Now;
        private readonly DatabaseFixture _fx;

        public EfAccountProfileReadStoreTests(DatabaseFixture fx)
        {
            _fx = fx;
        }

        [Fact]
        public async Task GetProfileAsync_ComputesDistinctDifficultyPointsAndSubmitAcceptanceRate()
        {
            int aliceId;
            using (var db = _fx.CreateContext())
            {
                User alice = DatabaseFixture.NewUser();
                db.Users.Add(alice);

                Problem easy1 = CreateProblem("Easy 1", DatabaseFixture.Unique("prof-e1-"), Difficulty.Easy, ProblemStatus.Published);
                Problem easy2 = CreateProblem("Easy 2", DatabaseFixture.Unique("prof-e2-"), Difficulty.Easy, ProblemStatus.Published);
                Problem medium1 = CreateProblem("Medium 1", DatabaseFixture.Unique("prof-m1-"), Difficulty.Medium, ProblemStatus.Published);
                Problem hard1 = CreateProblem("Hard 1", DatabaseFixture.Unique("prof-h1-"), Difficulty.Hard, ProblemStatus.Published);
                Problem archivedEasy = CreateProblem("Arch Easy", DatabaseFixture.Unique("prof-ae-"), Difficulty.Easy, ProblemStatus.Archived);
                db.Problems.Add(easy1);
                db.Problems.Add(easy2);
                db.Problems.Add(medium1);
                db.Problems.Add(hard1);
                db.Problems.Add(archivedEasy);
                db.SaveChanges();
                aliceId = alice.Id;

                // Two AC submits on easy1 (only counted once for solved & points; both count in submissions)
                db.Submissions.Add(CompletedSubmission(aliceId, easy1.Id, SubmissionKind.Submit, Verdict.Accepted));
                db.Submissions.Add(CompletedSubmission(aliceId, easy1.Id, SubmissionKind.Submit, Verdict.Accepted));
                // One AC on easy2 (+1) and one AC on medium1 (+2) and one AC on archivedEasy (+1, GĐ-09 retains credit)
                db.Submissions.Add(CompletedSubmission(aliceId, easy2.Id, SubmissionKind.Submit, Verdict.Accepted));
                db.Submissions.Add(CompletedSubmission(aliceId, medium1.Id, SubmissionKind.Submit, Verdict.Accepted));
                db.Submissions.Add(CompletedSubmission(aliceId, archivedEasy.Id, SubmissionKind.Submit, Verdict.Accepted));
                // One WA submit + one TLE submit + one RE submit (count toward total & verdict breakdown, not solved)
                db.Submissions.Add(CompletedSubmission(aliceId, hard1.Id, SubmissionKind.Submit, Verdict.WrongAnswer));
                db.Submissions.Add(CompletedSubmission(aliceId, hard1.Id, SubmissionKind.Submit, Verdict.TimeLimitExceeded));
                db.Submissions.Add(CompletedSubmission(aliceId, hard1.Id, SubmissionKind.Submit, Verdict.RuntimeError));
                // One Run AC on hard1 (excluded from solved, points, and acceptance rate — BR-10, F-33 AC1)
                db.Submissions.Add(CompletedSubmission(aliceId, hard1.Id, SubmissionKind.Run, Verdict.Accepted));
                // One InternalError submit (excluded per GĐ-24) and one Pending submit (excluded)
                db.Submissions.Add(CompletedSubmission(aliceId, hard1.Id, SubmissionKind.Submit, Verdict.InternalError));
                db.Submissions.Add(Submission.Create(aliceId, hard1.Id, Language.Python, SubmissionKind.Submit, "code", Now));
                db.SaveChanges();
            }

            var services = new ServiceCollection();
            services.AddInfrastructure(_fx.Database.ConnectionString);
            using (var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true }))
            using (var scope = provider.CreateScope())
            {
                var store = scope.ServiceProvider.GetRequiredService<IAccountProfileReadStore>();
                UserProfileDto profile = await store.GetProfileAsync(aliceId, CancellationToken.None);

                Assert.NotNull(profile);
                Assert.Equal(aliceId, profile.UserId);
                Assert.Equal(3, profile.EasySolved);     // easy1, easy2, archivedEasy
                Assert.Equal(1, profile.MediumSolved);   // medium1
                Assert.Equal(0, profile.HardSolved);     // hard1 was only Run AC / WA
                Assert.Equal(4, profile.SolvedTotal);
                Assert.Equal(5, profile.TotalPoints);    // 3*1 + 1*2 + 0*3
                Assert.Equal(4, profile.CSharpSolved);
                Assert.Equal(0, profile.PythonSolved);
                Assert.Equal(0, profile.CppSolved);
                Assert.Equal(8, profile.TotalSubmissions);    // 5 AC + 1 WA + 1 TLE + 1 RE (excludes Run, IE, Pending)
                Assert.Equal(5, profile.AcceptedSubmissions);
                Assert.Equal(1, profile.WrongAnswerSubmissions);
                Assert.Equal(1, profile.TimeLimitSubmissions);
                Assert.Equal(1, profile.OtherFailedSubmissions);
                Assert.Equal(62.5, profile.AcceptanceRatePercent);
                Assert.Equal(1, profile.BestStreakDays);
            }
        }

        [Fact]
        public async Task GetProfileAsync_ComputesBestStreakDaysFromCompletedSubmitsOnly()
        {
            int userId;
            int emptyUserId;
            using (var db = _fx.CreateContext())
            {
                User streaker = DatabaseFixture.NewUser();
                User freshUser = DatabaseFixture.NewUser();
                db.Users.Add(streaker);
                db.Users.Add(freshUser);

                Problem problem = CreateProblem("Streak Prob", DatabaseFixture.Unique("prof-st-"), Difficulty.Easy, ProblemStatus.Published);
                db.Problems.Add(problem);
                db.SaveChanges();
                userId = streaker.Id;
                emptyUserId = freshUser.Id;

                // 2-day streak (Nov 28 with two submits + Nov 29)
                db.Submissions.Add(CompletedSubmissionAt(userId, problem.Id, SubmissionKind.Submit, Verdict.WrongAnswer, new DateTime(2026, 11, 28, 8, 0, 0, DateTimeKind.Utc)));
                db.Submissions.Add(CompletedSubmissionAt(userId, problem.Id, SubmissionKind.Submit, Verdict.Accepted, new DateTime(2026, 11, 28, 22, 0, 0, DateTimeKind.Utc)));
                db.Submissions.Add(CompletedSubmissionAt(userId, problem.Id, SubmissionKind.Submit, Verdict.Accepted, new DateTime(2026, 11, 29, 10, 0, 0, DateTimeKind.Utc)));

                // Gap on Nov 30: Run, InternalError, and Pending must NOT bridge the gap
                var gapDay = new DateTime(2026, 11, 30, 12, 0, 0, DateTimeKind.Utc);
                db.Submissions.Add(CompletedSubmissionAt(userId, problem.Id, SubmissionKind.Run, Verdict.Accepted, gapDay));
                db.Submissions.Add(CompletedSubmissionAt(userId, problem.Id, SubmissionKind.Submit, Verdict.InternalError, gapDay));
                db.Submissions.Add(Submission.Create(userId, problem.Id, Language.Python, SubmissionKind.Submit, "code", gapDay));

                // 3-day streak in Vietnam time UTC+7 (Dec 1, Dec 2, Dec 3; 16:59 UTC == 23:59 +07 on Dec 3)
                db.Submissions.Add(CompletedSubmissionAt(userId, problem.Id, SubmissionKind.Submit, Verdict.WrongAnswer, new DateTime(2026, 12, 1, 9, 0, 0, DateTimeKind.Utc)));
                db.Submissions.Add(CompletedSubmissionAt(userId, problem.Id, SubmissionKind.Submit, Verdict.TimeLimitExceeded, new DateTime(2026, 12, 2, 15, 0, 0, DateTimeKind.Utc)));
                db.Submissions.Add(CompletedSubmissionAt(userId, problem.Id, SubmissionKind.Submit, Verdict.Accepted, new DateTime(2026, 12, 3, 16, 59, 0, DateTimeKind.Utc)));

                db.SaveChanges();
            }

            var services = new ServiceCollection();
            services.AddInfrastructure(_fx.Database.ConnectionString);
            using (var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true }))
            using (var scope = provider.CreateScope())
            {
                var store = scope.ServiceProvider.GetRequiredService<IAccountProfileReadStore>();

                UserProfileDto streakerProfile = await store.GetProfileAsync(userId, CancellationToken.None);
                UserProfileDto emptyProfile = await store.GetProfileAsync(emptyUserId, CancellationToken.None);

                Assert.NotNull(streakerProfile);
                Assert.Equal(3, streakerProfile.BestStreakDays);
                Assert.NotNull(emptyProfile);
                Assert.Equal(0, emptyProfile.BestStreakDays);
            }
        }

        [Fact]
        public async Task GetActiveUserStateAsync_ReflectsLockAndRoleChangesImmediately()
        {
            int userId;
            using (var db = _fx.CreateContext())
            {
                User bob = DatabaseFixture.NewUser();
                db.Users.Add(bob);
                db.SaveChanges();
                userId = bob.Id;
            }

            var services = new ServiceCollection();
            services.AddInfrastructure(_fx.Database.ConnectionString);
            using (var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true }))
            {
                using (var scope = provider.CreateScope())
                {
                    var store = scope.ServiceProvider.GetRequiredService<IAccountProfileReadStore>();
                    ActiveUserStateDto initial = await store.GetActiveUserStateAsync(userId, CancellationToken.None);
                    Assert.NotNull(initial);
                    Assert.False(initial.IsLocked);
                    Assert.Equal(Role.User, initial.Role);
                }

                using (var db = _fx.CreateContext())
                {
                    User bob = await db.Users.FindAsync(userId);
                    bob.Lock();
                    bob.ChangeRole(Role.Admin);
                    await db.SaveChangesAsync();
                }

                using (var scope = provider.CreateScope())
                {
                    var store = scope.ServiceProvider.GetRequiredService<IAccountProfileReadStore>();
                    ActiveUserStateDto updated = await store.GetActiveUserStateAsync(userId, CancellationToken.None);
                    Assert.NotNull(updated);
                    Assert.True(updated.IsLocked);
                    Assert.Equal(Role.Admin, updated.Role);
                }
            }
        }

        [Fact]
        public async Task GetActiveUserStateAsync_PopulatesStreakSummaryAcrossActiveGraceAndBrokenStates()
        {
            int userId;
            using (var db = _fx.CreateContext())
            {
                User alice = DatabaseFixture.NewUser();
                db.Users.Add(alice);

                Problem problem = CreateProblem("Header Streak", DatabaseFixture.Unique("prof-hs-"), Difficulty.Easy, ProblemStatus.Published);
                db.Problems.Add(problem);
                db.SaveChanges();
                userId = alice.Id;

                // Dec 4 10:00 +07 and Dec 5 23:59 +07 (16:59 UTC)
                db.Submissions.Add(CompletedSubmissionAt(userId, problem.Id, SubmissionKind.Submit, Verdict.WrongAnswer, new DateTime(2026, 12, 4, 3, 0, 0, DateTimeKind.Utc)));
                db.Submissions.Add(CompletedSubmissionAt(userId, problem.Id, SubmissionKind.Submit, Verdict.Accepted, new DateTime(2026, 12, 5, 16, 59, 0, DateTimeKind.Utc)));

                // Non-counting attempts on Dec 6 08:00 +07 (Run, InternalError, Pending)
                var dec6Vn = new DateTime(2026, 12, 6, 1, 0, 0, DateTimeKind.Utc);
                db.Submissions.Add(CompletedSubmissionAt(userId, problem.Id, SubmissionKind.Run, Verdict.Accepted, dec6Vn));
                db.Submissions.Add(CompletedSubmissionAt(userId, problem.Id, SubmissionKind.Submit, Verdict.InternalError, dec6Vn));
                db.Submissions.Add(Submission.Create(userId, problem.Id, Language.CSharp, SubmissionKind.Submit, "code", dec6Vn));

                db.SaveChanges();
            }

            var clock = new StubClock(new DateTime(2026, 12, 5, 10, 0, 0, DateTimeKind.Utc)); // Dec 5 17:00 +07 -> Active (2)
            var services = new ServiceCollection();
            services.AddInfrastructure(_fx.Database.ConnectionString);
            services.AddSingleton<IClock>(clock);

            using (var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true }))
            {
                using (var scope = provider.CreateScope())
                {
                    var store = scope.ServiceProvider.GetRequiredService<IAccountProfileReadStore>();
                    ActiveUserStateDto activeState = await store.GetActiveUserStateAsync(userId, CancellationToken.None);
                    Assert.NotNull(activeState.Streak);
                    Assert.Equal(2, activeState.Streak.CurrentStreakDays);
                    Assert.Equal(2, activeState.Streak.BestStreakDays);
                    Assert.Equal(StreakStatus.Active, activeState.Streak.Status);
                }

                // Dec 6 10:00 +07 -> only Run/IE/Pending today, so still GracePeriod (2)
                clock.UtcNow = new DateTime(2026, 12, 6, 3, 0, 0, DateTimeKind.Utc);
                using (var scope = provider.CreateScope())
                {
                    var store = scope.ServiceProvider.GetRequiredService<IAccountProfileReadStore>();
                    ActiveUserStateDto graceState = await store.GetActiveUserStateAsync(userId, CancellationToken.None);
                    Assert.Equal(2, graceState.Streak.CurrentStreakDays);
                    Assert.Equal(2, graceState.Streak.BestStreakDays);
                    Assert.Equal(StreakStatus.GracePeriod, graceState.Streak.Status);
                }

                // Dec 7 00:05 +07 (Dec 6 17:05 UTC) -> missed Dec 6, streak broken -> 0 (best stays 2)
                clock.UtcNow = new DateTime(2026, 12, 6, 17, 5, 0, DateTimeKind.Utc);
                using (var scope = provider.CreateScope())
                {
                    var store = scope.ServiceProvider.GetRequiredService<IAccountProfileReadStore>();
                    ActiveUserStateDto brokenState = await store.GetActiveUserStateAsync(userId, CancellationToken.None);
                    Assert.Equal(0, brokenState.Streak.CurrentStreakDays);
                    Assert.Equal(2, brokenState.Streak.BestStreakDays);
                    Assert.Equal(StreakStatus.Broken, brokenState.Streak.Status);
                }
            }
        }

        [Fact]
        public async Task GetActiveUserStateAsync_TreatsActiveTemporaryLockAsLockedUntilClockReachesExpiry()
        {
            int userId;
            DateTime lockedUntil = Now.AddMinutes(30);
            using (var db = _fx.CreateContext())
            {
                User bob = DatabaseFixture.NewUser();
                bob.TemporaryLock(lockedUntil, Now);
                db.Users.Add(bob);
                db.SaveChanges();
                userId = bob.Id;
            }

            var clock = new StubClock(Now.AddMinutes(15));
            var services = new ServiceCollection();
            services.AddInfrastructure(_fx.Database.ConnectionString);
            services.AddSingleton<IClock>(clock);

            using (var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true }))
            {
                using (var scope = provider.CreateScope())
                {
                    var store = scope.ServiceProvider.GetRequiredService<IAccountProfileReadStore>();
                    ActiveUserStateDto duringLock = await store.GetActiveUserStateAsync(userId, CancellationToken.None);
                    Assert.NotNull(duringLock);
                    Assert.True(duringLock.IsLocked);
                    Assert.Null(duringLock.Streak);
                }

                // At exact boundary LockedUntil == UtcNow, temporary lock is no longer active.
                clock.UtcNow = lockedUntil;
                using (var scope = provider.CreateScope())
                {
                    var store = scope.ServiceProvider.GetRequiredService<IAccountProfileReadStore>();
                    ActiveUserStateDto atExpiry = await store.GetActiveUserStateAsync(userId, CancellationToken.None);
                    Assert.NotNull(atExpiry);
                    Assert.False(atExpiry.IsLocked);
                    Assert.NotNull(atExpiry.Streak);
                }

                clock.UtcNow = lockedUntil.AddMinutes(1);
                using (var scope = provider.CreateScope())
                {
                    var store = scope.ServiceProvider.GetRequiredService<IAccountProfileReadStore>();
                    ActiveUserStateDto afterExpiry = await store.GetActiveUserStateAsync(userId, CancellationToken.None);
                    Assert.NotNull(afterExpiry);
                    Assert.False(afterExpiry.IsLocked);
                }
            }
        }

        private sealed class StubClock : IClock
        {
            public StubClock(DateTime utcNow)
            {
                UtcNow = utcNow;
            }

            public DateTime UtcNow { get; set; }
        }

        private static Submission CompletedSubmission(int userId, int problemId, SubmissionKind kind, Verdict verdict)
        {
            return CompletedSubmissionAt(userId, problemId, kind, verdict, Now);
        }

        private static Submission CompletedSubmissionAt(int userId, int problemId, SubmissionKind kind, Verdict verdict, DateTime when)
        {
            Submission sub = Submission.Create(userId, problemId, Language.CSharp, kind, "code", when);
            sub.StartJudging();
            int passed = verdict == Verdict.Accepted ? 2 : 0;
            sub.Complete(verdict, passed, 2, 12, null, null, when);
            return sub;
        }

        private static Problem CreateProblem(string title, string slug, Difficulty difficulty, ProblemStatus status)
        {
            Problem problem = Problem.Create(
                title,
                Slug.Create(slug),
                "Desc",
                difficulty,
                "{\"name\":\"solve\",\"params\":[{\"name\":\"x\",\"type\":\"int\"}],\"returns\":\"int\"}",
                2000,
                256,
                Now);
            problem.AddTestCase("1", "1", false, 1, Now);
            problem.AddTestCase("2", "2", true, 2, Now);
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
    }
}
