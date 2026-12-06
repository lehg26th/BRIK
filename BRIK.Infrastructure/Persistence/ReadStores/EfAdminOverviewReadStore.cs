using System;
using System.Data.Entity;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Abstractions;
using BRIK.Application.Admin;
using BRIK.Domain.Enums;

namespace BRIK.Infrastructure.Persistence.ReadStores
{
    /// <summary>
    /// EF6 read-only query store for Admin dashboard overview metrics (/Admin/Default.aspx).
    /// Executes sequential GroupBy/aggregate queries with AsNoTracking() on the scoped AppDbContext.
    /// </summary>
    internal sealed class EfAdminOverviewReadStore : IAdminOverviewReadStore
    {
        private readonly AppDbContext _db;
        private readonly IClock _clock;

        public EfAdminOverviewReadStore(AppDbContext db, IClock clock)
        {
            if (db == null) throw new ArgumentNullException("db");
            if (clock == null) throw new ArgumentNullException("clock");

            _db = db;
            _clock = clock;
        }

        public async Task<AdminOverviewDto> GetOverviewAsync(CancellationToken cancellationToken)
        {
            Stopwatch sw = Stopwatch.StartNew();
            DateTime utcNow = _clock.UtcNow;

            var problemRows = await _db.Problems
                .AsNoTracking()
                .GroupBy(p => p.Status)
                .Select(g => new { Status = g.Key, Count = g.Count() })
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);

            var userRows = await _db.Users
                .AsNoTracking()
                .Select(u => new
                {
                    u.Role,
                    IsLocked = u.IsLocked || (u.LockedUntil.HasValue && u.LockedUntil.Value > utcNow)
                })
                .GroupBy(u => new { u.Role, u.IsLocked })
                .Select(g => new { g.Key.Role, g.Key.IsLocked, Count = g.Count() })
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);

            int totalTags = await _db.Tags
                .AsNoTracking()
                .CountAsync(cancellationToken)
                .ConfigureAwait(false);

            var submissionRows = await _db.Submissions
                .AsNoTracking()
                .GroupBy(s => new { s.Kind, s.Status, s.Verdict })
                .Select(g => new
                {
                    g.Key.Kind,
                    g.Key.Status,
                    g.Key.Verdict,
                    Count = g.Count()
                })
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);

            sw.Stop();

            int publishedProblems = problemRows.Where(r => r.Status == ProblemStatus.Published).Sum(r => r.Count);
            int draftProblems = problemRows.Where(r => r.Status == ProblemStatus.Draft).Sum(r => r.Count);
            int archivedProblems = problemRows.Where(r => r.Status == ProblemStatus.Archived).Sum(r => r.Count);
            int totalProblems = problemRows.Sum(r => r.Count);

            int totalUsers = userRows.Sum(r => r.Count);
            int adminUsers = userRows.Where(r => r.Role == Role.Admin).Sum(r => r.Count);
            int lockedUsers = userRows.Where(r => r.IsLocked).Sum(r => r.Count);

            int totalSubmitCount = submissionRows
                .Where(r => r.Kind == SubmissionKind.Submit)
                .Sum(r => r.Count);
            int completedSubmitCount = submissionRows
                .Where(r => r.Kind == SubmissionKind.Submit && r.Status == SubmissionStatus.Completed)
                .Sum(r => r.Count);
            int acceptedSubmitCount = submissionRows
                .Where(r => r.Kind == SubmissionKind.Submit
                    && r.Status == SubmissionStatus.Completed
                    && r.Verdict == Verdict.Accepted)
                .Sum(r => r.Count);
            int pendingCount = submissionRows
                .Where(r => r.Status == SubmissionStatus.Pending)
                .Sum(r => r.Count);
            int runningCount = submissionRows
                .Where(r => r.Status == SubmissionStatus.Running)
                .Sum(r => r.Count);

            return new AdminOverviewDto
            {
                TotalProblems = totalProblems,
                PublishedProblems = publishedProblems,
                DraftProblems = draftProblems,
                ArchivedProblems = archivedProblems,
                TotalUsers = totalUsers,
                AdminUsers = adminUsers,
                LockedUsers = lockedUsers,
                TotalTags = totalTags,
                TotalSubmitCount = totalSubmitCount,
                CompletedSubmitCount = completedSubmitCount,
                AcceptedSubmitCount = acceptedSubmitCount,
                PendingCount = pendingCount,
                RunningCount = runningCount,
                DbLatencyMs = sw.ElapsedMilliseconds,
                CheckedAtUtc = _clock.UtcNow
            };
        }
    }
}
