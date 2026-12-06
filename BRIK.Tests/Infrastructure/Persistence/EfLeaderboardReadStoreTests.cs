using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Abstractions;
using BRIK.Application.Common;
using BRIK.Application.Leaderboard;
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
    public sealed class EfLeaderboardReadStoreTests
    {
        private static readonly DateTime BaseTime = DatabaseFixture.Now;
        private readonly DatabaseFixture _fx;

        public EfLeaderboardReadStoreTests(DatabaseFixture fx)
        {
            _fx = fx;
        }

        [Fact]
        public async Task GetPage_AndCommunityStats_FilterSortAndCountPublishedSubmitUsers()
        {
            string prefix = DatabaseFixture.Unique("lb-");
            LeaderboardCommunityStatsDto beforeStats;

            using (ServiceProvider provider = BuildProvider(null))
            using (IServiceScope scope = provider.CreateScope())
            {
                var queries = scope.ServiceProvider.GetRequiredService<ILeaderboardQueries>();
                beforeStats = await queries.GetCommunityStatsAsync(CancellationToken.None);
            }

            User alice = User.Register(prefix + "_alice", prefix + "_a@example.com", "hash-a", BaseTime);
            User bob = User.Register(prefix + "_bob", prefix + "_b@example.com", "hash-b", BaseTime);
            User lockedUser = User.Register(prefix + "_locked", prefix + "_l@example.com", "hash-l", BaseTime);
            lockedUser.Lock();

            Problem easyProb1 = CreatePublishedProblem(prefix + "-e1", Difficulty.Easy);
            Problem easyProb2 = CreatePublishedProblem(prefix + "-e2", Difficulty.Easy);
            Problem hardProb = CreatePublishedProblem(prefix + "-h1", Difficulty.Hard);
            Problem draftProb = DatabaseFixture.NewProblem(prefix + "-drf");

            using (var db = _fx.CreateContext())
            {
                db.Users.Add(alice);
                db.Users.Add(bob);
                db.Users.Add(lockedUser);
                db.Problems.Add(easyProb1);
                db.Problems.Add(easyProb2);
                db.Problems.Add(hardProb);
                db.Problems.Add(draftProb);
                db.SaveChanges();

                // alice: 1 Hard = 3 points (1 solved)
                Submission s1 = Submission.Create(alice.Id, hardProb.Id, Language.CSharp, SubmissionKind.Submit, "code", BaseTime.AddMinutes(1));
                s1.StartJudging();
                s1.Complete(Verdict.Accepted, 1, 1, 10, null, null, BaseTime.AddMinutes(1));

                // bob: 2 Easy = 2 points (2 solved)
                Submission s2 = Submission.Create(bob.Id, easyProb1.Id, Language.Python, SubmissionKind.Submit, "code", BaseTime.AddMinutes(2));
                s2.StartJudging();
                s2.Complete(Verdict.Accepted, 1, 1, 10, null, null, BaseTime.AddMinutes(2));

                Submission s3 = Submission.Create(bob.Id, easyProb2.Id, Language.Cpp, SubmissionKind.Submit, "code", BaseTime.AddMinutes(3));
                s3.StartJudging();
                s3.Complete(Verdict.Accepted, 1, 1, 10, null, null, BaseTime.AddMinutes(3));

                // Run submission (should NOT increment JudgedSubmissions)
                Submission runOnly = Submission.Create(bob.Id, hardProb.Id, Language.CSharp, SubmissionKind.Run, "code", BaseTime.AddMinutes(4));
                runOnly.StartJudging();
                runOnly.Complete(Verdict.Accepted, 1, 1, 5, null, null, BaseTime.AddMinutes(4));

                db.Submissions.Add(s1);
                db.Submissions.Add(s2);
                db.Submissions.Add(s3);
                db.Submissions.Add(runOnly);
                db.SaveChanges();
            }

            using (ServiceProvider provider = BuildProvider(alice.Id))
            using (IServiceScope scope = provider.CreateScope())
            {
                var queries = scope.ServiceProvider.GetRequiredService<ILeaderboardQueries>();

                LeaderboardCommunityStatsDto afterStats = await queries.GetCommunityStatsAsync(CancellationToken.None);
                Assert.Equal(beforeStats.RankedUsers + 2, afterStats.RankedUsers);
                Assert.Equal(beforeStats.JudgedSubmissions + 3, afterStats.JudgedSubmissions);
                Assert.Equal(beforeStats.PublishedProblems + 3, afterStats.PublishedProblems);

                PagedResult<LeaderboardEntryDto> bySearch = queries.GetPage(
                    new LeaderboardFilterOptions { Search = prefix, Sort = LeaderboardSort.SolvedDesc },
                    0,
                    10);
                Assert.Equal(2, bySearch.Total);
                Assert.Equal(bob.UserName, bySearch.Items[0].UserName);
                Assert.Equal(alice.UserName, bySearch.Items[1].UserName);
                Assert.True(bySearch.Items[1].Rank < bySearch.Items[0].Rank);

                PagedResult<LeaderboardEntryDto> byHard = queries.GetPage(
                    new LeaderboardFilterOptions { Search = prefix, DifficultyFilter = Difficulty.Hard },
                    0,
                    10);
                LeaderboardEntryDto onlyHard = Assert.Single(byHard.Items);
                Assert.Equal(alice.UserName, onlyHard.UserName);
            }
        }

        private static Problem CreatePublishedProblem(string slug, Difficulty difficulty)
        {
            Problem problem = Problem.Create(
                "Title " + slug,
                Slug.Create(slug),
                "Description",
                difficulty,
                "{\"name\":\"f\",\"params\":[],\"returns\":\"int\"}",
                1500,
                128,
                BaseTime);
            problem.AddTestCase("1", "1", false, 1, BaseTime);
            problem.AddTestCase("2", "2", true, 2, BaseTime);
            problem.Publish();
            return problem;
        }

        private ServiceProvider BuildProvider(int? currentUserId)
        {
            var services = new ServiceCollection();
            services.AddInfrastructure(_fx.Database.ConnectionString);
            services.AddLeaderboardReadStore();
            services.AddLeaderboardQueries();
            services.AddScoped<ICurrentUser>(_ => new StubCurrentUser(currentUserId));
            return services.BuildServiceProvider(new ServiceProviderOptions
            {
                ValidateScopes = true,
                ValidateOnBuild = true
            });
        }

        private sealed class StubCurrentUser : ICurrentUser
        {
            private readonly int? _userId;

            public StubCurrentUser(int? userId)
            {
                _userId = userId;
            }

            public bool IsAuthenticated { get { return _userId.HasValue; } }
            public int? UserId { get { return _userId; } }
            public string UserName { get { return _userId.HasValue ? "user" : null; } }
            public bool IsAdmin { get { return false; } }
        }
    }
}
