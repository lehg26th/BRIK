using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Abstractions;
using BRIK.Application.Admin;
using BRIK.Domain.Enums;

namespace BRIK.Infrastructure.Persistence.ReadStores
{
    /// <summary>
    /// EF6 read-only query store for Admin user listing with solved/submission counts (F-42).
    /// Uses separate GroupBy aggregate queries to avoid N+1 roundtrips.
    /// </summary>
    internal sealed class EfAdminUserReadStore : IAdminUserReadStore
    {
        private readonly AppDbContext _db;
        private readonly IClock _clock;

        public EfAdminUserReadStore(AppDbContext db, IClock clock)
        {
            if (db == null) throw new ArgumentNullException("db");
            if (clock == null) throw new ArgumentNullException("clock");

            _db = db;
            _clock = clock;
        }

        public async Task<IReadOnlyList<AdminUserListItemDto>> GetUsersAsync(CancellationToken cancellationToken)
        {
            DateTime utcNow = _clock.UtcNow;

            var users = await _db.Users
                .AsNoTracking()
                .OrderBy(u => u.Id)
                .Select(u => new
                {
                    u.Id,
                    u.UserName,
                    u.Email,
                    u.Role,
                    u.IsLocked,
                    u.LockedUntil,
                    u.CreatedAt
                })
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);

            if (users.Count == 0)
            {
                return Array.Empty<AdminUserListItemDto>();
            }

            // Distinct accepted problems per user on non-Draft problems (consistent with BR-10).
            var solvedRows = await _db.Submissions
                .AsNoTracking()
                .Where(s => s.Kind == SubmissionKind.Submit
                    && s.Status == SubmissionStatus.Completed
                    && s.Verdict == Verdict.Accepted)
                .Join(
                    _db.Problems.AsNoTracking().Where(p => p.Status != ProblemStatus.Draft),
                    s => s.ProblemId,
                    p => p.Id,
                    (s, p) => new { s.UserId, s.ProblemId })
                .Distinct()
                .GroupBy(x => x.UserId)
                .Select(g => new { UserId = g.Key, Count = g.Count() })
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);

            var submissionRows = await _db.Submissions
                .AsNoTracking()
                .Where(s => s.Kind == SubmissionKind.Submit
                    && s.Status == SubmissionStatus.Completed
                    && s.Verdict.HasValue
                    && s.Verdict != Verdict.InternalError)
                .GroupBy(s => s.UserId)
                .Select(g => new { UserId = g.Key, Count = g.Count() })
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);

            Dictionary<int, int> solvedByUser = solvedRows.ToDictionary(x => x.UserId, x => x.Count);
            Dictionary<int, int> submissionsByUser = submissionRows.ToDictionary(x => x.UserId, x => x.Count);

            var result = new List<AdminUserListItemDto>(users.Count);
            foreach (var user in users)
            {
                int solvedCount;
                solvedByUser.TryGetValue(user.Id, out solvedCount);

                int submissionCount;
                submissionsByUser.TryGetValue(user.Id, out submissionCount);

                result.Add(new AdminUserListItemDto
                {
                    Id = user.Id,
                    UserName = user.UserName,
                    Email = user.Email,
                    Role = user.Role,
                    IsLocked = user.IsLocked,
                    IsTemporarilyLocked = user.LockedUntil.HasValue && user.LockedUntil.Value > utcNow,
                    LockedUntil = user.LockedUntil,
                    SolvedCount = solvedCount,
                    SubmissionCount = submissionCount,
                    CreatedAt = user.CreatedAt
                });
            }

            return result.AsReadOnly();
        }
    }
}
