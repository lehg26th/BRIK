using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Abstractions;
using BRIK.Domain.Interfaces;
using BRIK.Domain.Entities;
using BRIK.Domain.Enums;
using BRIK.Domain.Events;
using BRIK.Domain.ValueObjects;
using BRIK.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace BRIK.Tests.Infrastructure.Persistence
{
    [Collection(DatabaseCollection.Name)]
    [Trait("Category", "Database")]
    public class RepositoryTests
    {
        private static readonly DateTime Now = DatabaseFixture.Now;
        private static readonly CancellationToken Ct = CancellationToken.None;
        private readonly DatabaseFixture _fx;

        public RepositoryTests(DatabaseFixture fx)
        {
            _fx = fx;
        }

        private sealed class RecordingHandler : IDomainEventHandler<SubmissionJudgedEvent>
        {
            public readonly List<SubmissionJudgedEvent> Received = new List<SubmissionJudgedEvent>();

            public Task HandleAsync(SubmissionJudgedEvent e, CancellationToken ct)
            {
                Received.Add(e);
                return Task.FromResult(0);
            }
        }

        private ServiceProvider BuildProvider(RecordingHandler handler = null)
        {
            var services = new ServiceCollection();
            services.AddInfrastructure(_fx.Database.ConnectionString);
            if (handler != null) services.AddSingleton<IDomainEventHandler<SubmissionJudgedEvent>>(handler);
            return services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });
        }

        private int SaveTag(string name)
        {
            using (var db = _fx.CreateContext())
            {
                var tag = Tag.Create(name, Now);
                db.Tags.Add(tag);
                db.SaveChanges();
                return tag.Id;
            }
        }

        private int CountTags()
        {
            using (var db = _fx.CreateContext())
            {
                return db.Tags.Count();
            }
        }

        private int SaveProblemWithTests(string slug, int sampleCount, int hiddenCount, params int[] tagIds)
        {
            using (var db = _fx.CreateContext())
            {
                var problem = DatabaseFixture.NewProblem(slug);
                db.Problems.Add(problem);
                db.SaveChanges();
                var order = 1;
                for (var i = 0; i < sampleCount; i++) problem.AddTestCase("in", "out", false, order++, Now);
                for (var i = 0; i < hiddenCount; i++) problem.AddTestCase("in", "out", true, order++, Now);
                foreach (var tagId in tagIds) problem.AddTag(db.Tags.Single(t => t.Id == tagId));
                db.SaveChanges();
                return problem.Id;
            }
        }

        // ---------- ProblemRepository ----------

        [Fact]
        public async Task GetForUpdateAsync_LoadsTestCasesAndTags()
        {
            var tagA = SaveTag(DatabaseFixture.Unique("ta"));
            var tagB = SaveTag(DatabaseFixture.Unique("tb"));
            var id = SaveProblemWithTests(DatabaseFixture.Unique("p-"), 2, 1, tagA, tagB);

            using (var provider = BuildProvider())
            using (var scope = provider.CreateScope())
            {
                var repo = scope.ServiceProvider.GetRequiredService<IProblemRepository>();
                var problem = await repo.GetForUpdateAsync(id, Ct);

                Assert.NotNull(problem);
                Assert.Equal(3, problem.TestCases.Count);
                Assert.Equal(1, problem.HiddenTestCount);
                Assert.Equal(2, problem.SampleTestCount);
                Assert.Equal(2, problem.Tags.Count);
            }
        }

        [Fact]
        public async Task GetForUpdate_NotFound_ReturnsNull()
        {
            using (var provider = BuildProvider())
            using (var scope = provider.CreateScope())
            {
                var repo = scope.ServiceProvider.GetRequiredService<IProblemRepository>();
                Assert.Null(await repo.GetForUpdateAsync(int.MaxValue, Ct));
            }
        }

        [Fact]
        public async Task RemoveTestCase_DeleteTestCase_SaveChanges_DeletesOnlyThatRow()
        {
            var id = SaveProblemWithTests(DatabaseFixture.Unique("p-"), 2, 1);

            using (var provider = BuildProvider())
            using (var scope = provider.CreateScope())
            {
                var repo = scope.ServiceProvider.GetRequiredService<IProblemRepository>();
                var uow = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
                var problem = await repo.GetForUpdateAsync(id, Ct);
                var victim = problem.TestCases.First(t => t.IsHidden);

                var removed = problem.RemoveTestCase(victim.Id);
                repo.DeleteTestCase(removed);
                await uow.SaveChangesAsync(Ct);
            }

            using (var db = _fx.CreateContext())
            {
                var remaining = db.Problems.Include("TestCaseSet").Single(p => p.Id == id).TestCases;
                Assert.Equal(2, remaining.Count);
                Assert.All(remaining, t => Assert.False(t.IsHidden));
            }
        }

        [Fact]
        public void DeleteTestCase_Null_Throws()
        {
            using (var provider = BuildProvider())
            using (var scope = provider.CreateScope())
            {
                var repo = scope.ServiceProvider.GetRequiredService<IProblemRepository>();
                Assert.Throws<ArgumentNullException>(() => repo.DeleteTestCase(null));
            }
        }

        [Fact]
        public async Task SetTags_WithTagsFromTagRepository_DoesNotInsertNewTags()
        {
            var t1 = SaveTag(DatabaseFixture.Unique("s1"));
            var t2 = SaveTag(DatabaseFixture.Unique("s2"));
            var id = SaveProblemWithTests(DatabaseFixture.Unique("p-"), 1, 1);
            var before = CountTags();

            using (var provider = BuildProvider())
            using (var scope = provider.CreateScope())
            {
                var problems = scope.ServiceProvider.GetRequiredService<IProblemRepository>();
                var tags = scope.ServiceProvider.GetRequiredService<ITagRepository>();
                var uow = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();

                var problem = await problems.GetForUpdateAsync(id, Ct);
                problem.SetTags(await tags.GetByIdsAsync(new[] { t1, t2 }, Ct));
                await uow.SaveChangesAsync(Ct);
            }

            Assert.Equal(before, CountTags());
            using (var db = _fx.CreateContext())
            {
                var saved = db.Problems.Include("TagSet").Single(p => p.Id == id);
                Assert.Equal(new[] { t1, t2 }.OrderBy(x => x), saved.Tags.Select(t => t.Id).OrderBy(x => x));
            }
        }

        [Fact]
        public async Task AddTag_WithTagFromTagRepository_DoesNotInsertNewTag()
        {
            var t1 = SaveTag(DatabaseFixture.Unique("a1"));
            var id = SaveProblemWithTests(DatabaseFixture.Unique("p-"), 1, 1);
            var before = CountTags();

            using (var provider = BuildProvider())
            using (var scope = provider.CreateScope())
            {
                var problems = scope.ServiceProvider.GetRequiredService<IProblemRepository>();
                var tags = scope.ServiceProvider.GetRequiredService<ITagRepository>();
                var uow = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();

                var problem = await problems.GetForUpdateAsync(id, Ct);
                problem.AddTag(await tags.GetByIdAsync(t1, Ct));
                await uow.SaveChangesAsync(Ct);
            }

            Assert.Equal(before, CountTags());
        }

        [Fact]
        public async Task ExistsBySlugAsync_WithAndWithoutExclusion()
        {
            var slug = DatabaseFixture.Unique("exists-");
            var id = SaveProblemWithTests(slug, 1, 1);

            using (var provider = BuildProvider())
            using (var scope = provider.CreateScope())
            {
                var repo = scope.ServiceProvider.GetRequiredService<IProblemRepository>();
                var s = Slug.Create(slug);

                Assert.True(await repo.ExistsBySlugAsync(s, null, Ct));
                Assert.False(await repo.ExistsBySlugAsync(s, id, Ct));
                Assert.True(await repo.ExistsBySlugAsync(s, id + 1000000, Ct));
                Assert.False(await repo.ExistsBySlugAsync(Slug.Create(DatabaseFixture.Unique("nope-")), null, Ct));
                await Assert.ThrowsAsync<ArgumentNullException>(() => repo.ExistsBySlugAsync(null, null, Ct));
            }
        }

        [Fact]
        public async Task IsPublishedAsync_DraftFalse_PublishedTrue_ArchivedFalse_MissingFalse()
        {
            var id = SaveProblemWithTests(DatabaseFixture.Unique("p-"), 1, 1);

            using (var provider = BuildProvider())
            using (var scope = provider.CreateScope())
            {
                var repo = scope.ServiceProvider.GetRequiredService<IProblemRepository>();
                var uow = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();

                Assert.False(await repo.IsPublishedAsync(id, Ct));

                var problem = await repo.GetForUpdateAsync(id, Ct);
                problem.Publish();
                await uow.SaveChangesAsync(Ct);
                Assert.True(await repo.IsPublishedAsync(id, Ct));

                problem.Archive();
                await uow.SaveChangesAsync(Ct);
                Assert.False(await repo.IsPublishedAsync(id, Ct));

                Assert.False(await repo.IsPublishedAsync(int.MaxValue, Ct));
            }
        }

        // ---------- UserRepository ----------

        [Fact]
        public async Task UserRepository_ExistsAndGetByUserName()
        {
            var user = DatabaseFixture.NewUser();
            _fx.SaveUser(user);

            using (var provider = BuildProvider())
            using (var scope = provider.CreateScope())
            {
                var repo = scope.ServiceProvider.GetRequiredService<IUserRepository>();

                Assert.True(await repo.ExistsByUserNameAsync(user.UserName, Ct));
                Assert.True(await repo.ExistsByUserNameAsync("  " + user.UserName + "  ", Ct));
                Assert.False(await repo.ExistsByUserNameAsync(DatabaseFixture.Unique("nobody"), Ct));
                Assert.False(await repo.ExistsByUserNameAsync("  ", Ct));
                Assert.False(await repo.ExistsByUserNameAsync(null, Ct));

                var found = await repo.GetByUserNameAsync(user.UserName, Ct);
                Assert.NotNull(found);
                Assert.Equal(user.Id, found.Id);
                Assert.Null(await repo.GetByUserNameAsync(DatabaseFixture.Unique("nobody"), Ct));
                Assert.Null(await repo.GetByUserNameAsync("", Ct));

                Assert.Equal(user.Id, (await repo.GetByIdAsync(user.Id, Ct)).Id);
                Assert.Null(await repo.GetByIdAsync(int.MaxValue, Ct));
            }
        }

        [Fact]
        public async Task UserRepository_ExistsByEmail_TrimsAndLowerCases()
        {
            var user = DatabaseFixture.NewUser();
            _fx.SaveUser(user);

            using (var provider = BuildProvider())
            using (var scope = provider.CreateScope())
            {
                var repo = scope.ServiceProvider.GetRequiredService<IUserRepository>();

                Assert.True(await repo.ExistsByEmailAsync(user.Email, Ct));
                Assert.True(await repo.ExistsByEmailAsync("  " + user.Email.ToUpperInvariant() + "  ", Ct));
                Assert.False(await repo.ExistsByEmailAsync(DatabaseFixture.Unique("x") + "@example.com", Ct));
                Assert.False(await repo.ExistsByEmailAsync(" ", Ct));
                Assert.False(await repo.ExistsByEmailAsync(null, Ct));
            }
        }

        [Fact]
        public async Task UserRepository_CountActiveAdminsAsync_CountsOnlyUnlockedAdmins()
        {
            int before;
            using (var provider = BuildProvider())
            using (var scope = provider.CreateScope())
            {
                before = await scope.ServiceProvider.GetRequiredService<IUserRepository>().CountActiveAdminsAsync(Now, Ct);
            }

            User regularUser = DatabaseFixture.NewUser();
            User lockedAdmin = DatabaseFixture.NewUser();
            lockedAdmin.ChangeRole(Role.Admin);
            lockedAdmin.Lock();
            User tempLockedAdmin = DatabaseFixture.NewUser();
            tempLockedAdmin.ChangeRole(Role.Admin);
            tempLockedAdmin.TemporaryLock(Now.AddMinutes(10), Now);
            User activeAdmin = DatabaseFixture.NewUser();
            activeAdmin.ChangeRole(Role.Admin);

            _fx.SaveUser(regularUser);
            _fx.SaveUser(lockedAdmin);
            _fx.SaveUser(tempLockedAdmin);

            using (var provider = BuildProvider())
            using (var scope = provider.CreateScope())
            {
                var repo = scope.ServiceProvider.GetRequiredService<IUserRepository>();
                // LockedUntil > now is excluded; LockedUntil <= now is counted.
                Assert.Equal(before, await repo.CountActiveAdminsAsync(Now, Ct));
                Assert.Equal(before + 1, await repo.CountActiveAdminsAsync(Now.AddMinutes(10), Ct));
            }

            _fx.SaveUser(activeAdmin);

            using (var provider = BuildProvider())
            using (var scope = provider.CreateScope())
            {
                var repo = scope.ServiceProvider.GetRequiredService<IUserRepository>();
                var uow = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();

                Assert.Equal(before + 1, await repo.CountActiveAdminsAsync(Now, Ct));
                Assert.Equal(before + 2, await repo.CountActiveAdminsAsync(Now.AddMinutes(10), Ct));

                User loadedActive = await repo.GetByIdAsync(activeAdmin.Id, Ct);
                loadedActive.Lock();
                await uow.SaveChangesAsync(Ct);
                Assert.Equal(before, await repo.CountActiveAdminsAsync(Now, Ct));
                Assert.Equal(before + 1, await repo.CountActiveAdminsAsync(Now.AddMinutes(10), Ct));

                User loadedLocked = await repo.GetByIdAsync(lockedAdmin.Id, Ct);
                loadedLocked.Unlock();
                await uow.SaveChangesAsync(Ct);
                Assert.Equal(before + 1, await repo.CountActiveAdminsAsync(Now, Ct));

                loadedLocked.ChangeRole(Role.User);
                await uow.SaveChangesAsync(Ct);
                Assert.Equal(before, await repo.CountActiveAdminsAsync(Now, Ct));
            }
        }

        // ---------- SubmissionRepository ----------

        private int NewPublishableProblemId()
        {
            return SaveProblemWithTests(DatabaseFixture.Unique("p-"), 1, 1);
        }

        private void SaveSubmission(int userId, int problemId, SubmissionKind kind, Verdict? verdict, DateTime createdAt)
        {
            using (var db = _fx.CreateContext())
            {
                var s = Submission.Create(userId, problemId, Language.Python, kind, "print(1)", createdAt);
                if (verdict.HasValue)
                {
                    db.Submissions.Add(s);
                    db.SaveChanges();
                    s.StartJudging();
                    if (verdict.Value == Verdict.Accepted)
                        s.Complete(Verdict.Accepted, 2, 2, 10, null, null, createdAt);
                    else
                        s.Complete(Verdict.WrongAnswer, 1, 2, 10, 1, null, createdAt);
                }
                else
                {
                    db.Submissions.Add(s);
                }
                db.SaveChanges();
            }
        }

        [Fact]
        public async Task CountSinceAsync_CountsRunAndSubmit_AtOrAfterThreshold_ForUserOnly()
        {
            var user = DatabaseFixture.NewUser();
            var other = DatabaseFixture.NewUser();
            _fx.SaveUser(user);
            _fx.SaveUser(other);
            var problem = NewPublishableProblemId();
            var since = Now;

            SaveSubmission(user.Id, problem, SubmissionKind.Submit, null, since.AddSeconds(-1)); // before: not counted
            SaveSubmission(user.Id, problem, SubmissionKind.Submit, null, since);                // boundary: counted
            SaveSubmission(user.Id, problem, SubmissionKind.Run, null, since.AddSeconds(5));     // run counted
            SaveSubmission(other.Id, problem, SubmissionKind.Submit, null, since.AddSeconds(5)); // other user

            using (var provider = BuildProvider())
            using (var scope = provider.CreateScope())
            {
                var repo = scope.ServiceProvider.GetRequiredService<ISubmissionRepository>();
                Assert.Equal(2, await repo.CountSinceAsync(user.Id, since, Ct));
                Assert.Equal(0, await repo.CountSinceAsync(user.Id, since.AddDays(1), Ct));
            }
        }

        [Fact]
        public async Task HasAcceptedSubmitAsync_IgnoresRunAndNonAcceptedVerdicts()
        {
            var user = DatabaseFixture.NewUser();
            _fx.SaveUser(user);
            var problem = NewPublishableProblemId();
            var otherProblem = NewPublishableProblemId();

            SaveSubmission(user.Id, problem, SubmissionKind.Run, Verdict.Accepted, Now);        // run AC: ignored
            SaveSubmission(user.Id, problem, SubmissionKind.Submit, Verdict.WrongAnswer, Now);  // WA: ignored
            SaveSubmission(user.Id, problem, SubmissionKind.Submit, null, Now);                 // pending: ignored

            using (var provider = BuildProvider())
            using (var scope = provider.CreateScope())
            {
                var repo = scope.ServiceProvider.GetRequiredService<ISubmissionRepository>();
                Assert.False(await repo.HasAcceptedSubmitAsync(user.Id, problem, Ct));

                SaveSubmission(user.Id, problem, SubmissionKind.Submit, Verdict.Accepted, Now);
                Assert.True(await repo.HasAcceptedSubmitAsync(user.Id, problem, Ct));
                Assert.False(await repo.HasAcceptedSubmitAsync(user.Id, otherProblem, Ct));
                Assert.False(await repo.HasAcceptedSubmitAsync(user.Id + 1000000, problem, Ct));
            }
        }

        // ---------- TagRepository ----------

        [Fact]
        public async Task TagRepository_ExistsByNameAsync_WithExclusion_AndTrim()
        {
            var name = DatabaseFixture.Unique("tag");
            var id = SaveTag(name);

            using (var provider = BuildProvider())
            using (var scope = provider.CreateScope())
            {
                var repo = scope.ServiceProvider.GetRequiredService<ITagRepository>();

                Assert.True(await repo.ExistsByNameAsync(name, null, Ct));
                Assert.True(await repo.ExistsByNameAsync("  " + name + " ", null, Ct));
                Assert.False(await repo.ExistsByNameAsync(name, id, Ct));
                Assert.True(await repo.ExistsByNameAsync(name, id + 1000000, Ct));
                Assert.False(await repo.ExistsByNameAsync(DatabaseFixture.Unique("none"), null, Ct));
                Assert.False(await repo.ExistsByNameAsync(" ", null, Ct));
            }
        }

        [Fact]
        public async Task TagRepository_GetByIds_SkipsUnknownDuplicatesAndInvalid()
        {
            var id = SaveTag(DatabaseFixture.Unique("g"));

            using (var provider = BuildProvider())
            using (var scope = provider.CreateScope())
            {
                var repo = scope.ServiceProvider.GetRequiredService<ITagRepository>();

                var result = await repo.GetByIdsAsync(new[] { id, id, int.MaxValue, 0, -5 }, Ct);
                Assert.Single(result);
                Assert.Empty(await repo.GetByIdsAsync(null, Ct));
                Assert.Empty(await repo.GetByIdsAsync(new int[0], Ct));
            }
        }

        [Fact]
        public async Task TagRepository_Remove_DetachesTagFromProblems()
        {
            var tag = SaveTag(DatabaseFixture.Unique("rm"));
            var problemId = SaveProblemWithTests(DatabaseFixture.Unique("p-"), 1, 1, tag);

            using (var provider = BuildProvider())
            using (var scope = provider.CreateScope())
            {
                var repo = scope.ServiceProvider.GetRequiredService<ITagRepository>();
                var uow = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
                repo.Remove(await repo.GetByIdAsync(tag, Ct));
                await uow.SaveChangesAsync(Ct);
            }

            using (var db = _fx.CreateContext())
            {
                Assert.Empty(db.Problems.Include("TagSet").Single(p => p.Id == problemId).Tags);
                Assert.False(db.Tags.Any(t => t.Id == tag));
            }
        }

        // ---------- UnitOfWork ----------

        private async Task<int> SaveRunningSubmission(IServiceProvider sp, int userId, int problemId, SubmissionKind kind)
        {
            var repo = sp.GetRequiredService<ISubmissionRepository>();
            var uow = sp.GetRequiredService<IUnitOfWork>();
            var s = Submission.Create(userId, problemId, Language.CSharp, kind, "code", Now);
            repo.Add(s);
            await uow.SaveChangesAsync(Ct);
            Assert.Empty(s.DomainEvents);
            return s.Id;
        }

        [Fact]
        public async Task UnitOfWork_SubmitCompleted_DispatchesExactlyOneEventAndClearsEntity()
        {
            var user = DatabaseFixture.NewUser();
            _fx.SaveUser(user);
            var problem = NewPublishableProblemId();
            var handler = new RecordingHandler();

            using (var provider = BuildProvider(handler))
            using (var scope = provider.CreateScope())
            {
                var sp = scope.ServiceProvider;
                var id = await SaveRunningSubmission(sp, user.Id, problem, SubmissionKind.Submit);
                var repo = sp.GetRequiredService<ISubmissionRepository>();
                var uow = sp.GetRequiredService<IUnitOfWork>();

                var submission = await repo.GetByIdAsync(id, Ct);
                submission.StartJudging();
                submission.Complete(Verdict.Accepted, 2, 2, 5, null, null, Now);
                Assert.Single(submission.DomainEvents);

                var written = await uow.SaveChangesAsync(Ct);

                Assert.True(written > 0);
                Assert.Single(handler.Received);
                var e = handler.Received[0];
                Assert.Equal(id, e.SubmissionId);
                Assert.Equal(user.Id, e.UserId);
                Assert.Equal(problem, e.ProblemId);
                Assert.Equal(Verdict.Accepted, e.Verdict);
                Assert.Empty(submission.DomainEvents);

                // A second save must not re-dispatch.
                await uow.SaveChangesAsync(Ct);
                Assert.Single(handler.Received);
            }
        }

        [Fact]
        public async Task UnitOfWork_RunCompleted_RaisesNoEvent()
        {
            var user = DatabaseFixture.NewUser();
            _fx.SaveUser(user);
            var problem = NewPublishableProblemId();
            var handler = new RecordingHandler();

            using (var provider = BuildProvider(handler))
            using (var scope = provider.CreateScope())
            {
                var sp = scope.ServiceProvider;
                var id = await SaveRunningSubmission(sp, user.Id, problem, SubmissionKind.Run);
                var submission = await sp.GetRequiredService<ISubmissionRepository>().GetByIdAsync(id, Ct);
                submission.StartJudging();
                submission.Complete(Verdict.Accepted, 2, 2, 5, null, null, Now);

                await sp.GetRequiredService<IUnitOfWork>().SaveChangesAsync(Ct);

                Assert.Empty(handler.Received);
            }
        }

        private sealed class ThrowingHandler : IDomainEventHandler<SubmissionJudgedEvent>
        {
            public Task HandleAsync(SubmissionJudgedEvent e, CancellationToken ct)
            {
                throw new InvalidOperationException("handler boom");
            }
        }

        private sealed class CancellingTokenHandler : IDomainEventHandler<SubmissionJudgedEvent>
        {
            private readonly CancellationTokenSource _cts;
            public readonly List<CancellationToken> Tokens = new List<CancellationToken>();
            public CancellingTokenHandler(CancellationTokenSource cts) { _cts = cts; }

            public Task HandleAsync(SubmissionJudgedEvent e, CancellationToken ct)
            {
                Tokens.Add(ct);
                _cts.Cancel();   // the "request" is cancelled while handlers run
                return Task.FromResult(0);
            }
        }

        private async Task<Submission> PrepareCompletedSubmit(IServiceProvider sp, int userId, int problemId)
        {
            var id = await SaveRunningSubmission(sp, userId, problemId, SubmissionKind.Submit);
            var submission = await sp.GetRequiredService<ISubmissionRepository>().GetByIdAsync(id, Ct);
            submission.StartJudging();
            submission.Complete(Verdict.Accepted, 2, 2, 5, null, null, Now);
            return submission;
        }

        [Fact]
        public async Task UnitOfWork_HandlerThrows_SaveDoesNotThrow_DataCommitted_EventsCleared()
        {
            var user = DatabaseFixture.NewUser();
            _fx.SaveUser(user);
            var problem = NewPublishableProblemId();

            var services = new ServiceCollection();
            services.AddInfrastructure(_fx.Database.ConnectionString);
            services.AddScoped<IDomainEventHandler<SubmissionJudgedEvent>, ThrowingHandler>();
            int id;
            using (var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true }))
            using (var scope = provider.CreateScope())
            {
                var submission = await PrepareCompletedSubmit(scope.ServiceProvider, user.Id, problem);
                id = submission.Id;

                var written = await scope.ServiceProvider.GetRequiredService<IUnitOfWork>().SaveChangesAsync(Ct);

                Assert.True(written > 0);
                Assert.Empty(submission.DomainEvents);
            }

            using (var db = _fx.CreateContext())
            {
                var saved = db.Submissions.Single(s => s.Id == id);
                Assert.Equal(SubmissionStatus.Completed, saved.Status);
                Assert.Equal(Verdict.Accepted, saved.Verdict);
            }
        }

        [Fact]
        public async Task UnitOfWork_TokenCancelledAfterCommit_HandlersStillRunWithNoneToken()
        {
            var user = DatabaseFixture.NewUser();
            _fx.SaveUser(user);
            var problem = NewPublishableProblemId();
            var cts = new CancellationTokenSource();
            var first = new CancellingTokenHandler(cts);
            var second = new RecordingHandler();

            var services = new ServiceCollection();
            services.AddInfrastructure(_fx.Database.ConnectionString);
            services.AddSingleton<IDomainEventHandler<SubmissionJudgedEvent>>(first);
            services.AddSingleton<IDomainEventHandler<SubmissionJudgedEvent>>(second);
            using (var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true }))
            using (var scope = provider.CreateScope())
            {
                await PrepareCompletedSubmit(scope.ServiceProvider, user.Id, problem);

                await scope.ServiceProvider.GetRequiredService<IUnitOfWork>().SaveChangesAsync(cts.Token);

                Assert.True(cts.IsCancellationRequested);
                Assert.Single(first.Tokens);
                Assert.Equal(CancellationToken.None, first.Tokens[0]);
                Assert.False(first.Tokens[0].CanBeCanceled);
                Assert.Single(second.Received);   // still runs after the first handler cancelled the request token
            }
        }

        [Fact]
        public async Task UnitOfWork_NoHandlerRegistered_StillSaves()
        {
            var user = DatabaseFixture.NewUser();
            _fx.SaveUser(user);
            var problem = NewPublishableProblemId();

            using (var provider = BuildProvider())
            using (var scope = provider.CreateScope())
            {
                var sp = scope.ServiceProvider;
                var id = await SaveRunningSubmission(sp, user.Id, problem, SubmissionKind.Submit);
                var submission = await sp.GetRequiredService<ISubmissionRepository>().GetByIdAsync(id, Ct);
                submission.StartJudging();
                submission.Complete(Verdict.WrongAnswer, 1, 2, 5, 1, null, Now);
                await sp.GetRequiredService<IUnitOfWork>().SaveChangesAsync(Ct);
            }

            using (var db = _fx.CreateContext())
            {
                Assert.Equal(SubmissionStatus.Completed, db.Submissions.Single(s => s.UserId == user.Id).Status);
            }
        }
    }
}
