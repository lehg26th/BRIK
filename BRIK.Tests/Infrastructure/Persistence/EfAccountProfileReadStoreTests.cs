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

        private static Submission CompletedSubmission(int userId, int problemId, SubmissionKind kind, Verdict verdict)
        {
            Submission sub = Submission.Create(userId, problemId, Language.CSharp, kind, "code", Now);
            sub.StartJudging();
            int passed = verdict == Verdict.Accepted ? 2 : 0;
            sub.Complete(verdict, passed, 2, 12, null, null, Now);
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
