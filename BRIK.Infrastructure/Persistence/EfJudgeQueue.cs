using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Data.Entity.Infrastructure;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Abstractions;
using BRIK.Application.Judging;
using BRIK.Domain.Entities;
using BRIK.Domain.Enums;

namespace BRIK.Infrastructure.Persistence
{
    /// <summary>
    /// <see cref="IJudgeQueue"/> over the Submissions table (index (Status, Id)).
    /// <para>
    /// Every transition goes through the entity (<c>StartJudging</c>/<c>Requeue</c>) and is committed through
    /// <see cref="IUnitOfWork"/>, the single commit path of the solution (domain events, error translation),
    /// while the scoped <see cref="AppDbContext"/> is used for the queries and to detach losers.
    /// Each submission is saved on its own: Submission.RowVersion makes the UPDATE fail with
    /// <see cref="DbUpdateConcurrencyException"/> when another worker changed the row first, and that row is skipped (NF-15).
    /// </para>
    /// <para>
    /// Saves use <see cref="CancellationToken.None"/>: a commit is either done and reported, or not attempted,
    /// so a cancelled worker never owns a Running submission it does not know about.
    /// </para>
    /// </summary>
    internal sealed class EfJudgeQueue : IJudgeQueue
    {
        private readonly AppDbContext _db;
        private readonly IUnitOfWork _unitOfWork;

        public EfJudgeQueue(AppDbContext db, IUnitOfWork unitOfWork)
        {
            if (db == null) throw new ArgumentNullException("db");
            if (unitOfWork == null) throw new ArgumentNullException("unitOfWork");
            _db = db;
            _unitOfWork = unitOfWork;
        }

        public async Task<IReadOnlyList<int>> ClaimPendingAsync(int max, CancellationToken ct)
        {
            if (max <= 0) return new int[0];

            var candidates = await _db.Submissions
                                      .Where(s => s.Status == SubmissionStatus.Pending)
                                      .OrderBy(s => s.Id)
                                      .Take(max)
                                      .ToListAsync(ct)
                                      .ConfigureAwait(false);

            var claimed = new List<int>();
            foreach (var submission in candidates)
            {
                if (ct.IsCancellationRequested) break;   // keep what is already claimed: the caller tracks it

                submission.StartJudging();
                bool saved;
                try
                {
                    saved = await TrySaveAsync(submission).ConfigureAwait(false);
                }
                catch (Exception ex)
                {
                    if (claimed.Count == 0) throw;

                    // Do not lose the claims already committed: report them, the next poll surfaces the error again.
                    Trace.TraceError("Claim stopped after {0} submission(s) at SubmissionId={1}: {2}",
                                     claimed.Count, submission.Id, ex.Message);
                    break;
                }

                if (saved) claimed.Add(submission.Id);
            }

            return claimed;
        }

        public async Task<int> RequeueRunningAsync(CancellationToken ct)
        {
            var running = await _db.Submissions
                                   .Where(s => s.Status == SubmissionStatus.Running)
                                   .OrderBy(s => s.Id)
                                   .ToListAsync(ct)
                                   .ConfigureAwait(false);

            return await RequeueAllAsync(running).ConfigureAwait(false);
        }

        public async Task<int> RequeueAsync(IReadOnlyCollection<int> submissionIds, CancellationToken ct)
        {
            if (submissionIds == null) throw new ArgumentNullException("submissionIds");
            if (submissionIds.Count == 0) return 0;

            var ids = submissionIds.Distinct().ToList();
            var running = await _db.Submissions
                                   .Where(s => ids.Contains(s.Id) && s.Status == SubmissionStatus.Running)
                                   .OrderBy(s => s.Id)
                                   .ToListAsync(ct)
                                   .ConfigureAwait(false);

            return await RequeueAllAsync(running).ConfigureAwait(false);
        }

        private async Task<int> RequeueAllAsync(IEnumerable<Submission> running)
        {
            var count = 0;
            foreach (var submission in running)
            {
                submission.Requeue();
                if (await TrySaveAsync(submission).ConfigureAwait(false)) count++;
            }

            return count;
        }

        /// <summary>
        /// Saves the pending change of <paramref name="submission"/>. Returns false (and detaches it) when the row
        /// was changed by someone else since it was read; any other failure detaches it and is rethrown.
        /// </summary>
        private async Task<bool> TrySaveAsync(Submission submission)
        {
            try
            {
                await _unitOfWork.SaveChangesAsync(CancellationToken.None).ConfigureAwait(false);
                return true;
            }
            catch (DbUpdateConcurrencyException)
            {
                _db.Entry(submission).State = EntityState.Detached;   // another worker got there first
                return false;
            }
            catch
            {
                _db.Entry(submission).State = EntityState.Detached;   // keep the context usable for the next row
                throw;
            }
        }
    }
}
