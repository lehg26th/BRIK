using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Data.Entity.Infrastructure;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Abstractions;
using BRIK.Domain.Common;
using BRIK.Domain.Entities;
using BRIK.Domain.Enums;
using BRIK.Infrastructure.Persistence;
using Xunit;

namespace BRIK.Tests.Infrastructure.Persistence
{
    /// <summary>
    /// T29 / F-24 / F-31 / NF-15 against LocalDB. Own database (not the shared "Database" collection) because these
    /// tests count rows by status; every test starts from an empty Submissions table.
    /// </summary>
    [Trait("Category", "Database")]
    public class EfJudgeQueueTests : IClassFixture<DatabaseFixture>
    {
        private static readonly CancellationToken Ct = CancellationToken.None;
        private readonly DatabaseFixture _fx;
        private int _userId;
        private int _problemId;

        public EfJudgeQueueTests(DatabaseFixture fx)
        {
            _fx = fx;
            using (var db = _fx.CreateContext())
            {
                db.Database.ExecuteSqlCommand("DELETE FROM Submissions");
            }
            _userId = _fx.SaveUser(DatabaseFixture.NewUser());
            _problemId = _fx.SaveProblem(DatabaseFixture.NewProblem());
        }

        private sealed class NullDispatcher : IDomainEventDispatcher
        {
            public Task DispatchAsync(IEnumerable<IDomainEvent> domainEvents, CancellationToken cancellationToken)
            {
                return Task.FromResult(0);
            }
        }

        private static EfJudgeQueue NewQueue(AppDbContext db)
        {
            return new EfJudgeQueue(db, new UnitOfWork(db, new NullDispatcher()));
        }

        private List<int> Seed(int count, SubmissionStatus status = SubmissionStatus.Pending)
        {
            var ids = new List<int>();
            using (var db = _fx.CreateContext())
            {
                for (var i = 0; i < count; i++)
                {
                    var s = Submission.Create(_userId, _problemId, Language.Python, SubmissionKind.Submit, "print(1)", DatabaseFixture.Now);
                    if (status != SubmissionStatus.Pending) s.StartJudging();
                    if (status == SubmissionStatus.Completed)
                        s.Complete(Verdict.Accepted, 1, 1, 5, null, null, DatabaseFixture.Now);
                    db.Submissions.Add(s);
                    db.SaveChanges();
                    ids.Add(s.Id);
                }
            }
            return ids;
        }

        private Dictionary<int, SubmissionStatus> Statuses()
        {
            using (var db = _fx.CreateContext())
            {
                return db.Submissions.AsNoTracking().ToDictionary(s => s.Id, s => s.Status);
            }
        }

        // ---------- ClaimPendingAsync ----------

        [Fact]
        public async Task Claim_ReturnsOldestFirstByIdAndMarksRunning()
        {
            var ids = Seed(5);
            IReadOnlyList<int> claimed;
            using (var db = _fx.CreateContext())
                claimed = await NewQueue(db).ClaimPendingAsync(3, Ct);

            Assert.Equal(ids.Take(3).ToArray(), claimed.ToArray());
            var st = Statuses();
            Assert.All(ids.Take(3), id => Assert.Equal(SubmissionStatus.Running, st[id]));
            Assert.All(ids.Skip(3), id => Assert.Equal(SubmissionStatus.Pending, st[id]));
        }

        [Fact]
        public async Task Claim_MaxLargerThanPending_ReturnsAllPending()
        {
            var ids = Seed(2);
            using (var db = _fx.CreateContext())
            {
                var claimed = await NewQueue(db).ClaimPendingAsync(10, Ct);
                Assert.Equal(ids.ToArray(), claimed.ToArray());
            }
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public async Task Claim_NonPositiveMax_ReturnsEmptyAndChangesNothing(int max)
        {
            var ids = Seed(2);
            using (var db = _fx.CreateContext())
                Assert.Empty(await NewQueue(db).ClaimPendingAsync(max, Ct));

            Assert.All(ids, id => Assert.Equal(SubmissionStatus.Pending, Statuses()[id]));
        }

        [Fact]
        public async Task Claim_NothingPending_ReturnsEmpty()
        {
            Seed(1, SubmissionStatus.Running);
            Seed(1, SubmissionStatus.Completed);
            using (var db = _fx.CreateContext())
                Assert.Empty(await NewQueue(db).ClaimPendingAsync(5, Ct));
        }

        [Fact]
        public async Task Claim_SkipsRowChangedByAnotherWorkerSinceRead()
        {
            var ids = Seed(3);
            using (var db = _fx.CreateContext())
            {
                // Simulate the race: the queue has read the candidates, then another worker claims the first one.
                var queue = new RacingQueue(db, new UnitOfWork(db, new NullDispatcher()), _fx, ids[0]);
                var claimed = await queue.ClaimPendingAsync(3, Ct);

                Assert.Equal(new[] { ids[1], ids[2] }, claimed.ToArray());
            }
        }

        /// <summary>Wraps the unit of work: before the first save, another context claims the given submission.</summary>
        private sealed class RacingQueue
        {
            private readonly EfJudgeQueue _inner;

            public RacingQueue(AppDbContext db, IUnitOfWork uow, DatabaseFixture fx, int stolenId)
            {
                _inner = new EfJudgeQueue(db, new StealingUnitOfWork(uow, fx, stolenId));
            }

            public Task<IReadOnlyList<int>> ClaimPendingAsync(int max, CancellationToken ct)
            {
                return _inner.ClaimPendingAsync(max, ct);
            }
        }

        private sealed class StealingUnitOfWork : IUnitOfWork
        {
            private readonly IUnitOfWork _real;
            private readonly DatabaseFixture _fx;
            private readonly int _stolenId;
            private bool _done;

            public StealingUnitOfWork(IUnitOfWork real, DatabaseFixture fx, int stolenId)
            {
                _real = real;
                _fx = fx;
                _stolenId = stolenId;
            }

            public Task<int> SaveChangesAsync(CancellationToken cancellationToken)
            {
                if (!_done)
                {
                    _done = true;
                    using (var other = _fx.CreateContext())
                    {
                        other.Submissions.Single(s => s.Id == _stolenId).StartJudging();
                        other.SaveChanges();
                    }
                }
                return _real.SaveChangesAsync(cancellationToken);
            }
        }

        [Fact]
        public async Task Claim_TwoWorkersConcurrently_50Pending_EachSubmissionClaimedExactlyOnce()   // NF-15
        {
            var ids = Seed(50);

            async Task<IReadOnlyList<int>> Worker()
            {
                var all = new List<int>();
                using (var db = _fx.CreateContext())
                {
                    var queue = NewQueue(db);
                    while (true)
                    {
                        var batch = await queue.ClaimPendingAsync(4, Ct);
                        if (batch.Count == 0) break;
                        all.AddRange(batch);
                    }
                }
                return all;
            }

            var results = await Task.WhenAll(Task.Run(Worker), Task.Run(Worker));

            var total = results[0].Concat(results[1]).ToList();
            Assert.Equal(50, total.Count);
            Assert.Equal(50, total.Distinct().Count());
            Assert.Equal(ids.OrderBy(i => i).ToArray(), total.OrderBy(i => i).ToArray());
            Assert.All(Statuses().Values, s => Assert.Equal(SubmissionStatus.Running, s));
        }

        // ---------- RequeueRunningAsync ----------

        [Fact]
        public async Task RequeueRunning_ReturnsCountAndOnlyTouchesRunning()
        {
            var running = Seed(2, SubmissionStatus.Running);
            var pending = Seed(1);
            var completed = Seed(1, SubmissionStatus.Completed);

            using (var db = _fx.CreateContext())
                Assert.Equal(2, await NewQueue(db).RequeueRunningAsync(Ct));

            var st = Statuses();
            Assert.All(running, id => Assert.Equal(SubmissionStatus.Pending, st[id]));
            Assert.Equal(SubmissionStatus.Pending, st[pending[0]]);
            Assert.Equal(SubmissionStatus.Completed, st[completed[0]]);
        }

        [Fact]
        public async Task RequeueRunning_NoStuckJob_ReturnsZeroAndWritesNothing()   // F-31 AC2
        {
            Seed(1);
            Seed(1, SubmissionStatus.Completed);
            using (var db = _fx.CreateContext())
            {
                Assert.Equal(0, await NewQueue(db).RequeueRunningAsync(Ct));
                Assert.Empty(db.ChangeTracker.Entries().Where(e => e.State != EntityState.Unchanged));
            }
        }

        // ---------- RequeueAsync(ids) ----------

        [Fact]
        public async Task Requeue_OnlyRequeuesIdsStillRunning()
        {
            var running = Seed(2, SubmissionStatus.Running);
            var completed = Seed(1, SubmissionStatus.Completed);
            var pending = Seed(1);

            using (var db = _fx.CreateContext())
            {
                var n = await NewQueue(db).RequeueAsync(new[] { running[0], completed[0], pending[0] }, Ct);
                Assert.Equal(1, n);
            }

            var st = Statuses();
            Assert.Equal(SubmissionStatus.Pending, st[running[0]]);
            Assert.Equal(SubmissionStatus.Running, st[running[1]]);      // not in the list
            Assert.Equal(SubmissionStatus.Completed, st[completed[0]]);
            Assert.Equal(SubmissionStatus.Pending, st[pending[0]]);
        }

        [Fact]
        public async Task Requeue_DuplicateIds_CountedOnce()
        {
            var running = Seed(1, SubmissionStatus.Running);
            using (var db = _fx.CreateContext())
                Assert.Equal(1, await NewQueue(db).RequeueAsync(new[] { running[0], running[0] }, Ct));
        }

        [Fact]
        public async Task Requeue_EmptyList_ReturnsZero()
        {
            Seed(1, SubmissionStatus.Running);
            using (var db = _fx.CreateContext())
                Assert.Equal(0, await NewQueue(db).RequeueAsync(new int[0], Ct));

            Assert.All(Statuses().Values, s => Assert.Equal(SubmissionStatus.Running, s));
        }

        [Fact]
        public async Task Requeue_NullList_Throws()
        {
            using (var db = _fx.CreateContext())
                await Assert.ThrowsAsync<ArgumentNullException>(() => NewQueue(db).RequeueAsync(null, Ct));
        }
    }
}
