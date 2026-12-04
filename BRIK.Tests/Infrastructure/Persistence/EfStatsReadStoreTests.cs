using System;
using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Abstractions;
using BRIK.Application.Statistics;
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
    public class EfStatsReadStoreTests
    {
        private static readonly DateTime Now = DatabaseFixture.Now;
        private readonly DatabaseFixture _fx;

        public EfStatsReadStoreTests(DatabaseFixture fx)
        {
            _fx = fx;
        }

        [Fact]
        public async Task GetSiteStatsAsync_CountsPublishedProblemsJudgedSubmitsAndRankedUsers()
        {
            var services = new ServiceCollection();
            services.AddInfrastructure(_fx.Database.ConnectionString);

            using (var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true }))
            {
                SiteStatsDto before;
                using (var scope = provider.CreateScope())
                {
                    var store = scope.ServiceProvider.GetRequiredService<IStatsReadStore>();
                    before = await store.GetSiteStatsAsync(CancellationToken.None);
                }

                using (var db = _fx.CreateContext())
                {
                    User alice = DatabaseFixture.NewUser();
                    User bob = DatabaseFixture.NewUser();
                    db.Users.Add(alice);
                    db.Users.Add(bob);

                    Problem easyPublished = CreateProblem("Easy", DatabaseFixture.Unique("stats-e-"), Difficulty.Easy, true);
                    Problem hardPublished = CreateProblem("Hard", DatabaseFixture.Unique("stats-h-"), Difficulty.Hard, true);
                    Problem draftProblem = CreateProblem("Draft", DatabaseFixture.Unique("stats-d-"), Difficulty.Medium, false);
                    db.Problems.Add(easyPublished);
                    db.Problems.Add(hardPublished);
                    db.Problems.Add(draftProblem);
                    db.SaveChanges();

                    // Alice: 2 accepted Submit on published problems + 1 Run (excluded from judged & ranked)
                    Submission s1 = Submission.Create(alice.Id, easyPublished.Id, Language.CSharp, SubmissionKind.Submit, "code", Now);
                    s1.StartJudging();
                    s1.Complete(Verdict.Accepted, 2, 2, 10, null, null, Now);

                    Submission s2 = Submission.Create(alice.Id, hardPublished.Id, Language.Python, SubmissionKind.Submit, "code", Now);
                    s2.StartJudging();
                    s2.Complete(Verdict.Accepted, 2, 2, 15, null, null, Now);

                    Submission runOnly = Submission.Create(bob.Id, easyPublished.Id, Language.Cpp, SubmissionKind.Run, "code", Now);
                    runOnly.StartJudging();
                    runOnly.Complete(Verdict.Accepted, 1, 1, 5, null, null, Now);

                    // Bob: 1 completed WA Submit (counts toward judged, not ranked) + 1 pending Submit (excluded)
                    Submission waSubmit = Submission.Create(bob.Id, easyPublished.Id, Language.Cpp, SubmissionKind.Submit, "code", Now);
                    waSubmit.StartJudging();
                    waSubmit.Complete(Verdict.WrongAnswer, 1, 2, 20, 1, null, Now);

                    Submission pendingSubmit = Submission.Create(bob.Id, hardPublished.Id, Language.CSharp, SubmissionKind.Submit, "code", Now);

                    db.Submissions.Add(s1);
                    db.Submissions.Add(s2);
                    db.Submissions.Add(runOnly);
                    db.Submissions.Add(waSubmit);
                    db.Submissions.Add(pendingSubmit);
                    db.SaveChanges();
                }

                SiteStatsDto after;
                using (var scope = provider.CreateScope())
                {
                    var store = scope.ServiceProvider.GetRequiredService<IStatsReadStore>();
                    after = await store.GetSiteStatsAsync(CancellationToken.None);
                }

                Assert.Equal(before.TotalProblems + 2, after.TotalProblems);
                Assert.Equal(before.EasyProblems + 1, after.EasyProblems);
                Assert.Equal(before.MediumProblems, after.MediumProblems);
                Assert.Equal(before.HardProblems + 1, after.HardProblems);
                Assert.Equal(new[] { "C#", "Python 3", "C++17" }, after.Languages);
                Assert.Equal(before.JudgedSubmissions + 3, after.JudgedSubmissions);
                Assert.Equal(before.RankedUsers + 1, after.RankedUsers);
            }
        }

        private static Problem CreateProblem(string title, string slug, Difficulty difficulty, bool publish)
        {
            var problem = Problem.Create(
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
            if (publish)
            {
                problem.Publish();
            }
            return problem;
        }
    }
}
