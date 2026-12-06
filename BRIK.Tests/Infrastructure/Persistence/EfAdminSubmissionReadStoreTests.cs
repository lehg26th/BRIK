using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using BRIK.Application;
using BRIK.Application.Abstractions;
using BRIK.Application.Admin;
using BRIK.Application.Common;
using BRIK.Domain.Entities;
using BRIK.Domain.Enums;
using BRIK.Infrastructure;
using BRIK.Infrastructure.Persistence.ReadStores;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace BRIK.Tests.Infrastructure.Persistence
{
    [Collection(DatabaseCollection.Name)]
    [Trait("Category", "Database")]
    public sealed class EfAdminSubmissionReadStoreTests
    {
        private static readonly DateTime BaseTime = DatabaseFixture.Now;
        private readonly DatabaseFixture _fx;

        public EfAdminSubmissionReadStoreTests(DatabaseFixture fx)
        {
            _fx = fx;
        }

        [Fact]
        public async Task GetSubmissionsAsync_ReturnsAllUsersSubmissionsIncludingRunAndPendingOrderedNewestFirst()
        {
            User alice;
            User bob;
            Problem pubProblem;
            Problem draftProblem;
            int oldestId;
            int middleRunId;
            int newestPendingId;

            using (var db = _fx.CreateContext())
            {
                alice = DatabaseFixture.NewUser();
                bob = DatabaseFixture.NewUser();
                db.Users.Add(alice);
                db.Users.Add(bob);

                pubProblem = DatabaseFixture.NewProblem(DatabaseFixture.Unique("adm-sub-pub-"));
                pubProblem.AddTestCase("1", "1", false, 1, BaseTime);
                pubProblem.AddTestCase("2", "2", true, 2, BaseTime);
                pubProblem.Publish();

                draftProblem = DatabaseFixture.NewProblem(DatabaseFixture.Unique("adm-sub-drf-"));
                db.Problems.Add(pubProblem);
                db.Problems.Add(draftProblem);
                db.SaveChanges();

                DateTime t1 = BaseTime.AddMinutes(1);
                DateTime t2 = BaseTime.AddMinutes(2);
                DateTime t3 = BaseTime.AddMinutes(3);

                Submission sub1 = Submission.Create(alice.Id, pubProblem.Id, Language.CSharp, SubmissionKind.Submit, "code1", t1);
                sub1.StartJudging();
                sub1.Complete(Verdict.Accepted, 2, 2, 15, null, null, t1);

                Submission sub2 = Submission.Create(bob.Id, draftProblem.Id, Language.Python, SubmissionKind.Run, "code2", t2);
                sub2.StartJudging();
                sub2.Complete(Verdict.WrongAnswer, 1, 2, 22, 1, null, t2);

                Submission sub3 = Submission.Create(bob.Id, pubProblem.Id, Language.Cpp, SubmissionKind.Submit, "code3", t3);

                db.Submissions.Add(sub1);
                db.Submissions.Add(sub2);
                db.Submissions.Add(sub3);
                db.SaveChanges();

                oldestId = sub1.Id;
                middleRunId = sub2.Id;
                newestPendingId = sub3.Id;
            }

            using (ServiceProvider provider = BuildProvider(alice.Id, alice.UserName))
            using (IServiceScope scope = provider.CreateScope())
            {
                var readStore = scope.ServiceProvider.GetRequiredService<IAdminSubmissionReadStore>();
                var queries = scope.ServiceProvider.GetRequiredService<IAdminSubmissionQueries>();

                Assert.IsType<EfAdminSubmissionReadStore>(readStore);
                Assert.IsType<AdminSubmissionQueries>(queries);

                Result<IReadOnlyList<AdminSubmissionListItemDto>> result =
                    await queries.GetSubmissionsAsync(500, CancellationToken.None);

                Assert.True(result.IsSuccess);
                List<AdminSubmissionListItemDto> seeded = result.Value
                    .Where(s => s.Id == oldestId || s.Id == middleRunId || s.Id == newestPendingId)
                    .ToList();

                Assert.Equal(3, seeded.Count);
                Assert.Equal(newestPendingId, seeded[0].Id);
                Assert.Equal(middleRunId, seeded[1].Id);
                Assert.Equal(oldestId, seeded[2].Id);

                AdminSubmissionListItemDto newest = seeded[0];
                Assert.Equal(bob.Id, newest.UserId);
                Assert.Equal(bob.UserName, newest.UserName);
                Assert.Equal(pubProblem.Title, newest.ProblemTitle);
                Assert.Equal(pubProblem.SlugValue, newest.ProblemSlug);
                Assert.Equal(Language.Cpp, newest.Language);
                Assert.Equal(SubmissionKind.Submit, newest.Kind);
                Assert.Equal(SubmissionStatus.Pending, newest.Status);
                Assert.Null(newest.Verdict);
                Assert.Null(newest.RuntimeMs);

                AdminSubmissionListItemDto runRow = seeded[1];
                Assert.Equal(SubmissionKind.Run, runRow.Kind);
                Assert.Equal(draftProblem.Title, runRow.ProblemTitle);
                Assert.Equal(Verdict.WrongAnswer, runRow.Verdict);
                Assert.Equal(1, runRow.PassedTests);
                Assert.Equal(2, runRow.TotalTests);
                Assert.Equal(22, runRow.RuntimeMs);

                AdminSubmissionListItemDto oldest = seeded[2];
                Assert.Equal(alice.UserName, oldest.UserName);
                Assert.Equal(Verdict.Accepted, oldest.Verdict);
                Assert.Equal(15, oldest.RuntimeMs);
            }
        }

        [Fact]
        public async Task GetSubmissionsAsync_RespectsTakeLimit()
        {
            User user;
            Problem problem;
            int id1;
            int id2;
            int id3;

            using (var db = _fx.CreateContext())
            {
                user = DatabaseFixture.NewUser();
                db.Users.Add(user);
                problem = DatabaseFixture.NewProblem(DatabaseFixture.Unique("adm-sub-take-"));
                db.Problems.Add(problem);
                db.SaveChanges();

                DateTime farFuture = new DateTime(2099, 1, 1, 0, 0, 0, DateTimeKind.Utc);
                Submission s1 = Submission.Create(user.Id, problem.Id, Language.CSharp, SubmissionKind.Submit, "a", farFuture.AddSeconds(1));
                Submission s2 = Submission.Create(user.Id, problem.Id, Language.CSharp, SubmissionKind.Submit, "b", farFuture.AddSeconds(2));
                Submission s3 = Submission.Create(user.Id, problem.Id, Language.CSharp, SubmissionKind.Submit, "c", farFuture.AddSeconds(3));
                db.Submissions.Add(s1);
                db.Submissions.Add(s2);
                db.Submissions.Add(s3);
                db.SaveChanges();

                id1 = s1.Id;
                id2 = s2.Id;
                id3 = s3.Id;
            }

            using (ServiceProvider provider = BuildProvider(user.Id, user.UserName))
            using (IServiceScope scope = provider.CreateScope())
            {
                var readStore = scope.ServiceProvider.GetRequiredService<IAdminSubmissionReadStore>();
                IReadOnlyList<AdminSubmissionListItemDto> limited =
                    await readStore.GetSubmissionsAsync(2, CancellationToken.None);

                Assert.Equal(2, limited.Count);
                Assert.Equal(id3, limited[0].Id);
                Assert.Equal(id2, limited[1].Id);
                Assert.DoesNotContain(limited, item => item.Id == id1);
            }
        }

        private ServiceProvider BuildProvider(int userId, string userName)
        {
            var services = new ServiceCollection();
            services.AddApplication();
            services.AddInfrastructure(_fx.Database.ConnectionString);
            services.AddScoped<ICurrentUser>(_ => new AdminStubUser(userId, userName));
            return services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
        }

        private sealed class AdminStubUser : ICurrentUser
        {
            public AdminStubUser(int userId, string userName)
            {
                UserId = userId;
                UserName = userName;
            }

            public bool IsAuthenticated { get { return true; } }
            public int? UserId { get; private set; }
            public string UserName { get; private set; }
            public bool IsAdmin { get { return true; } }
        }
    }
}
