using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Submissions;
using BRIK.Domain.Entities;
using BRIK.Domain.Enums;
using BRIK.Infrastructure.Persistence;
using BRIK.Infrastructure.Persistence.ReadStores;
using Xunit;

namespace BRIK.Tests.Infrastructure.Persistence
{
    [Collection(DatabaseCollection.Name)]
    [Trait("Category", "Database")]
    public sealed class EfSubmissionReadStoreHistoryTests
    {
        private static readonly DateTime T = DatabaseFixture.Now;
        private readonly DatabaseFixture _fx;

        public EfSubmissionReadStoreHistoryTests(DatabaseFixture fx)
        {
            _fx = fx;
        }

        [Fact]
        public async Task GetMine_ExcludesRunSubmissions()
        {
            int problemId = _fx.SaveProblem(DatabaseFixture.NewProblem());
            int userId = _fx.SaveUser(DatabaseFixture.NewUser());
            int submit = Add(userId, problemId, SubmissionKind.Submit, 1);
            Add(userId, problemId, SubmissionKind.Run, 2);

            IReadOnlyList<UserSubmissionItemDto> items = await GetAsync(userId, 100);

            Assert.Equal(new[] { submit }, items.Select(i => i.Id).ToArray());
            Assert.All(items, i => Assert.Equal(SubmissionKind.Submit, i.Kind));
        }

        [Fact]
        public async Task GetMine_TakeAppliesToSubmitOnly_NotToRunsMixedIn()
        {
            int problemId = _fx.SaveProblem(DatabaseFixture.NewProblem());
            int userId = _fx.SaveUser(DatabaseFixture.NewUser());
            int olderSubmit = Add(userId, problemId, SubmissionKind.Submit, 1);
            int newerSubmit = Add(userId, problemId, SubmissionKind.Submit, 2);
            Add(userId, problemId, SubmissionKind.Run, 3);
            Add(userId, problemId, SubmissionKind.Run, 4);
            Add(userId, problemId, SubmissionKind.Run, 5);

            IReadOnlyList<UserSubmissionItemDto> items = await GetAsync(userId, 2);

            Assert.Equal(new[] { newerSubmit, olderSubmit }, items.Select(i => i.Id).ToArray());
        }

        [Fact]
        public async Task GetMine_OnlyRuns_ReturnsEmpty()
        {
            int problemId = _fx.SaveProblem(DatabaseFixture.NewProblem());
            int userId = _fx.SaveUser(DatabaseFixture.NewUser());
            Add(userId, problemId, SubmissionKind.Run, 1);
            Add(userId, problemId, SubmissionKind.Run, 2);

            IReadOnlyList<UserSubmissionItemDto> items = await GetAsync(userId, 100);

            Assert.Empty(items);
        }

        [Fact]
        public async Task GetMine_DoesNotIncludeOtherUsersSubmissions()
        {
            int problemId = _fx.SaveProblem(DatabaseFixture.NewProblem());
            int userId = _fx.SaveUser(DatabaseFixture.NewUser());
            int otherId = _fx.SaveUser(DatabaseFixture.NewUser());
            int mine = Add(userId, problemId, SubmissionKind.Submit, 1);
            Add(otherId, problemId, SubmissionKind.Submit, 2);
            Add(otherId, problemId, SubmissionKind.Run, 3);

            IReadOnlyList<UserSubmissionItemDto> items = await GetAsync(userId, 100);

            Assert.Equal(new[] { mine }, items.Select(i => i.Id).ToArray());
        }

        private async Task<IReadOnlyList<UserSubmissionItemDto>> GetAsync(int userId, int take)
        {
            using (AppDbContext db = _fx.CreateContext())
            {
                return await new EfSubmissionReadStore(db).GetUserSubmissionsAsync(userId, take, CancellationToken.None);
            }
        }

        private int Add(int userId, int problemId, SubmissionKind kind, int minutesAfterBase)
        {
            DateTime created = T.AddMinutes(minutesAfterBase);
            using (AppDbContext db = _fx.CreateContext())
            {
                Submission s = Submission.Create(userId, problemId, Language.Python, kind, "code", created);
                s.StartJudging();
                s.Complete(Verdict.Accepted, 5, 5, 10, null, null, created);
                db.Submissions.Add(s);
                db.SaveChanges();
                return s.Id;
            }
        }
    }
}
