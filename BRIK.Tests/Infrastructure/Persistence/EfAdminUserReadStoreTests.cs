using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using BRIK.Application;
using BRIK.Application.Abstractions;
using BRIK.Application.Accounts;
using BRIK.Application.Admin;
using BRIK.Application.Common;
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
    public sealed class EfAdminUserReadStoreTests
    {
        private static readonly DateTime Now = DatabaseFixture.Now;
        private readonly DatabaseFixture _fx;

        public EfAdminUserReadStoreTests(DatabaseFixture fx)
        {
            _fx = fx;
        }

        [Fact]
        public async Task GetUsersAsync_ComputesSolvedCountAndSubmissionCountAccurately()
        {
            int aliceId;
            int bobId;

            using (var db = _fx.CreateContext())
            {
                User alice = DatabaseFixture.NewUser();
                User bob = DatabaseFixture.NewUser();
                db.Users.Add(alice);
                db.Users.Add(bob);

                Problem pub1 = CreateProblem(DatabaseFixture.Unique("usr-pub1-"), ProblemStatus.Published);
                Problem pub2 = CreateProblem(DatabaseFixture.Unique("usr-pub2-"), ProblemStatus.Published);
                Problem archived = CreateProblem(DatabaseFixture.Unique("usr-arch-"), ProblemStatus.Archived);
                Problem draft = CreateProblem(DatabaseFixture.Unique("usr-draft-"), ProblemStatus.Draft);

                db.Problems.Add(pub1);
                db.Problems.Add(pub2);
                db.Problems.Add(archived);
                db.Problems.Add(draft);
                db.SaveChanges();

                aliceId = alice.Id;
                bobId = bob.Id;

                // Two Accepted submits on pub1 -> counts as 1 distinct solved, 2 submissions.
                db.Submissions.Add(CompletedSubmission(aliceId, pub1.Id, SubmissionKind.Submit, Verdict.Accepted));
                db.Submissions.Add(CompletedSubmission(aliceId, pub1.Id, SubmissionKind.Submit, Verdict.Accepted));
                // One Accepted submit on archived (non-Draft) -> +1 solved, +1 submission.
                db.Submissions.Add(CompletedSubmission(aliceId, archived.Id, SubmissionKind.Submit, Verdict.Accepted));
                // One Accepted submit on draft -> excluded from SolvedCount, included in SubmissionCount.
                db.Submissions.Add(CompletedSubmission(aliceId, draft.Id, SubmissionKind.Submit, Verdict.Accepted));
                // Run Accepted on pub2 -> excluded from both SolvedCount and SubmissionCount.
                db.Submissions.Add(CompletedSubmission(aliceId, pub2.Id, SubmissionKind.Run, Verdict.Accepted));
                // WrongAnswer submit on pub2 -> excluded from SolvedCount, included in SubmissionCount.
                db.Submissions.Add(CompletedSubmission(aliceId, pub2.Id, SubmissionKind.Submit, Verdict.WrongAnswer));
                // InternalError submit and Pending submit -> excluded from both.
                db.Submissions.Add(CompletedSubmission(aliceId, pub2.Id, SubmissionKind.Submit, Verdict.InternalError));
                db.Submissions.Add(Submission.Create(aliceId, pub2.Id, Language.Python, SubmissionKind.Submit, "code", Now));
                db.SaveChanges();
            }

            var clock = new MutableClock(Now);
            using (ServiceProvider provider = BuildProvider(clock))
            using (IServiceScope scope = provider.CreateScope())
            {
                var readStore = scope.ServiceProvider.GetRequiredService<IAdminUserReadStore>();
                IReadOnlyList<AdminUserListItemDto> users = await readStore.GetUsersAsync(CancellationToken.None);

                int aliceIndex = FindIndex(users, aliceId);
                int bobIndex = FindIndex(users, bobId);
                Assert.True(aliceIndex >= 0);
                Assert.True(bobIndex > aliceIndex);

                AdminUserListItemDto aliceDto = users[aliceIndex];
                AdminUserListItemDto bobDto = users[bobIndex];

                Assert.Equal(2, aliceDto.SolvedCount);
                Assert.Equal(5, aliceDto.SubmissionCount);

                Assert.Equal(0, bobDto.SolvedCount);
                Assert.Equal(0, bobDto.SubmissionCount);
            }
        }

        [Fact]
        public async Task GetUsersAsync_EvaluatesIsTemporarilyLockedUsingClockAndMapsUserFields()
        {
            User tempLocked = DatabaseFixture.NewUser();
            for (int i = 0; i < User.MaxFailedLoginAttempts; i++)
            {
                tempLocked.RegisterFailedLogin(Now);
            }

            User adminLocked = DatabaseFixture.NewUser();
            adminLocked.Lock();

            User activeAdmin = DatabaseFixture.NewUser();
            activeAdmin.ChangeRole(Role.Admin);

            _fx.SaveUser(tempLocked);
            _fx.SaveUser(adminLocked);
            _fx.SaveUser(activeAdmin);

            var clock = new MutableClock(Now.AddMinutes(10));
            using (ServiceProvider provider = BuildProvider(clock))
            {
                using (IServiceScope scope = provider.CreateScope())
                {
                    var readStore = scope.ServiceProvider.GetRequiredService<IAdminUserReadStore>();
                    IReadOnlyList<AdminUserListItemDto> users = await readStore.GetUsersAsync(CancellationToken.None);

                    AdminUserListItemDto tempDto = users.Single(u => u.Id == tempLocked.Id);
                    AdminUserListItemDto lockedDto = users.Single(u => u.Id == adminLocked.Id);
                    AdminUserListItemDto adminDto = users.Single(u => u.Id == activeAdmin.Id);

                    Assert.Equal(tempLocked.UserName, tempDto.UserName);
                    Assert.Equal(tempLocked.Email, tempDto.Email);
                    Assert.Equal(Role.User, tempDto.Role);
                    Assert.False(tempDto.IsLocked);
                    Assert.True(tempDto.IsTemporarilyLocked);
                    Assert.Equal(Now + User.LockoutDuration, tempDto.LockedUntil);
                    Assert.Equal(Now, tempDto.CreatedAt);

                    Assert.True(lockedDto.IsLocked);
                    Assert.False(lockedDto.IsTemporarilyLocked);
                    Assert.Null(lockedDto.LockedUntil);

                    Assert.Equal(Role.Admin, adminDto.Role);
                    Assert.False(adminDto.IsLocked);
                    Assert.False(adminDto.IsTemporarilyLocked);
                    Assert.Null(adminDto.LockedUntil);
                }

                // At exact LockedUntil boundary (Now + 15m), LockedUntil > UtcNow is false.
                clock.UtcNow = Now + User.LockoutDuration;
                using (IServiceScope scope = provider.CreateScope())
                {
                    var readStore = scope.ServiceProvider.GetRequiredService<IAdminUserReadStore>();
                    IReadOnlyList<AdminUserListItemDto> users = await readStore.GetUsersAsync(CancellationToken.None);

                    AdminUserListItemDto tempAfter = users.Single(u => u.Id == tempLocked.Id);
                    Assert.False(tempAfter.IsTemporarilyLocked);
                    Assert.Equal(Now + User.LockoutDuration, tempAfter.LockedUntil);
                }
            }
        }

        [Fact]
        public async Task AdminUserService_TemporaryLockAsync_EndToEndWithDatabase_PersistsLockedUntilAndUnlocks()
        {
            User callerAdmin = DatabaseFixture.NewUser();
            callerAdmin.ChangeRole(Role.Admin);
            User targetUser = DatabaseFixture.NewUser();

            _fx.SaveUser(callerAdmin);
            _fx.SaveUser(targetUser);

            var clock = new MutableClock(Now);
            using (ServiceProvider provider = BuildProvider(clock, callerAdmin.Id, callerAdmin.UserName))
            {
                using (IServiceScope scope = provider.CreateScope())
                {
                    var service = scope.ServiceProvider.GetRequiredService<IAdminUserService>();
                    var queries = scope.ServiceProvider.GetRequiredService<IAdminUserQueries>();
                    var profileStore = scope.ServiceProvider.GetRequiredService<IAccountProfileReadStore>();

                    Result selfResult = await service.TemporaryLockAsync(callerAdmin.Id, 60, CancellationToken.None);
                    Assert.True(selfResult.IsFailure);
                    Assert.Equal(AdminUserErrorCodes.CannotLockSelf, selfResult.Error.Code);

                    Result invalidDuration = await service.TemporaryLockAsync(targetUser.Id, 0, CancellationToken.None);
                    Assert.True(invalidDuration.IsFailure);
                    Assert.Equal(AdminUserErrorCodes.InvalidLockDuration, invalidDuration.Error.Code);

                    Result tempLockResult = await service.TemporaryLockAsync(targetUser.Id, 90, CancellationToken.None);
                    Assert.True(tempLockResult.IsSuccess);

                    Result<IReadOnlyList<AdminUserListItemDto>> listed = await queries.GetUsersAsync(CancellationToken.None);
                    Assert.True(listed.IsSuccess);
                    AdminUserListItemDto lockedDto = listed.Value.Single(u => u.Id == targetUser.Id);
                    Assert.False(lockedDto.IsLocked);
                    Assert.True(lockedDto.IsTemporarilyLocked);
                    Assert.Equal(Now.AddMinutes(90), lockedDto.LockedUntil);

                    ActiveUserStateDto activeState = await profileStore.GetActiveUserStateAsync(targetUser.Id, CancellationToken.None);
                    Assert.NotNull(activeState);
                    Assert.True(activeState.IsLocked);
                }

                using (IServiceScope scope = provider.CreateScope())
                {
                    var service = scope.ServiceProvider.GetRequiredService<IAdminUserService>();
                    var queries = scope.ServiceProvider.GetRequiredService<IAdminUserQueries>();
                    var profileStore = scope.ServiceProvider.GetRequiredService<IAccountProfileReadStore>();

                    Result unlockResult = await service.SetLockAsync(targetUser.Id, false, CancellationToken.None);
                    Assert.True(unlockResult.IsSuccess);

                    Result<IReadOnlyList<AdminUserListItemDto>> listedAfter = await queries.GetUsersAsync(CancellationToken.None);
                    Assert.True(listedAfter.IsSuccess);
                    AdminUserListItemDto unlockedDto = listedAfter.Value.Single(u => u.Id == targetUser.Id);
                    Assert.False(unlockedDto.IsLocked);
                    Assert.False(unlockedDto.IsTemporarilyLocked);
                    Assert.Null(unlockedDto.LockedUntil);

                    ActiveUserStateDto activeAfter = await profileStore.GetActiveUserStateAsync(targetUser.Id, CancellationToken.None);
                    Assert.NotNull(activeAfter);
                    Assert.False(activeAfter.IsLocked);
                }
            }
        }

        [Fact]
        public async Task AdminUserService_EndToEndWithDatabase_UnlocksLocksAndChangesRole()
        {
            User callerAdmin = DatabaseFixture.NewUser();
            callerAdmin.ChangeRole(Role.Admin);
            User targetUser = DatabaseFixture.NewUser();
            for (int i = 0; i < User.MaxFailedLoginAttempts; i++)
            {
                targetUser.RegisterFailedLogin(Now);
            }

            _fx.SaveUser(callerAdmin);
            _fx.SaveUser(targetUser);

            var clock = new MutableClock(Now.AddMinutes(5));
            using (ServiceProvider provider = BuildProvider(clock, callerAdmin.Id, callerAdmin.UserName))
            using (IServiceScope scope = provider.CreateScope())
            {
                var service = scope.ServiceProvider.GetRequiredService<IAdminUserService>();
                var queries = scope.ServiceProvider.GetRequiredService<IAdminUserQueries>();

                Result selfLock = await service.SetLockAsync(callerAdmin.Id, true, CancellationToken.None);
                Assert.True(selfLock.IsFailure);
                Assert.Equal(AdminUserErrorCodes.CannotLockSelf, selfLock.Error.Code);

                Result selfRole = await service.ChangeRoleAsync(callerAdmin.Id, Role.User, CancellationToken.None);
                Assert.True(selfRole.IsFailure);
                Assert.Equal(AdminUserErrorCodes.CannotChangeOwnRole, selfRole.Error.Code);

                Result unlockResult = await service.SetLockAsync(targetUser.Id, false, CancellationToken.None);
                Assert.True(unlockResult.IsSuccess);

                Result promoteResult = await service.ChangeRoleAsync(targetUser.Id, Role.Admin, CancellationToken.None);
                Assert.True(promoteResult.IsSuccess);

                Result lockResult = await service.SetLockAsync(targetUser.Id, true, CancellationToken.None);
                Assert.True(lockResult.IsSuccess);

                Result<IReadOnlyList<AdminUserListItemDto>> listed = await queries.GetUsersAsync(CancellationToken.None);
                Assert.True(listed.IsSuccess);

                AdminUserListItemDto updated = listed.Value.Single(u => u.Id == targetUser.Id);
                Assert.Equal(Role.Admin, updated.Role);
                Assert.True(updated.IsLocked);
                Assert.False(updated.IsTemporarilyLocked);
            }
        }

        private ServiceProvider BuildProvider(IClock clock, int adminId = 1, string adminName = "admin")
        {
            var services = new ServiceCollection();
            services.AddApplication();
            services.AddInfrastructure(_fx.Database.ConnectionString);
            services.AddSingleton<IClock>(clock);
            services.AddScoped<ICurrentUser>(_ => new AdminStubUser(adminId, adminName));
            return services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
        }

        private static int FindIndex(IReadOnlyList<AdminUserListItemDto> users, int userId)
        {
            for (int i = 0; i < users.Count; i++)
            {
                if (users[i].Id == userId)
                {
                    return i;
                }
            }
            return -1;
        }

        private static Problem CreateProblem(string slug, ProblemStatus status)
        {
            Problem problem = Problem.Create(
                "Title " + slug,
                Slug.Create(slug),
                "Desc",
                Difficulty.Easy,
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

        private static Submission CompletedSubmission(int userId, int problemId, SubmissionKind kind, Verdict verdict)
        {
            Submission submission = Submission.Create(userId, problemId, Language.CSharp, kind, "code", Now);
            submission.StartJudging();
            if (verdict == Verdict.Accepted)
            {
                submission.Complete(Verdict.Accepted, 2, 2, 10, null, null, Now);
            }
            else if (verdict == Verdict.InternalError)
            {
                submission.Complete(Verdict.InternalError, 0, 2, null, null, "err", Now);
            }
            else
            {
                submission.Complete(verdict, 1, 2, 10, 1, null, Now);
            }
            return submission;
        }

        private sealed class MutableClock : IClock
        {
            public MutableClock(DateTime utcNow) { UtcNow = utcNow; }
            public DateTime UtcNow { get; set; }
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
