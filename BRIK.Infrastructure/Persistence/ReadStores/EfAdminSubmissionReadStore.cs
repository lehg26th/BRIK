using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Abstractions;
using BRIK.Application.Admin;

namespace BRIK.Infrastructure.Persistence.ReadStores
{
    /// <summary>
    /// EF6 read-only query store for Admin platform-wide submission history (/Admin/Submissions.aspx, F-43).
    /// </summary>
    internal sealed class EfAdminSubmissionReadStore : IAdminSubmissionReadStore
    {
        private readonly AppDbContext _db;

        public EfAdminSubmissionReadStore(AppDbContext db)
        {
            if (db == null) throw new ArgumentNullException("db");
            _db = db;
        }

        public async Task<IReadOnlyList<AdminSubmissionListItemDto>> GetSubmissionsAsync(
            int take,
            CancellationToken cancellationToken)
        {
            int safeTake = take < 1 ? AdminSubmissionQueries.DefaultTake : take;

            List<AdminSubmissionListItemDto> items = await (
                from s in _db.Submissions.AsNoTracking()
                join p in _db.Problems.AsNoTracking() on s.ProblemId equals p.Id
                join u in _db.Users.AsNoTracking() on s.UserId equals u.Id
                orderby s.CreatedAt descending, s.Id descending
                select new AdminSubmissionListItemDto
                {
                    Id = s.Id,
                    UserId = s.UserId,
                    UserName = u.UserName,
                    ProblemId = s.ProblemId,
                    ProblemTitle = p.Title,
                    ProblemSlug = p.SlugValue,
                    Language = s.Language,
                    Kind = s.Kind,
                    Status = s.Status,
                    Verdict = s.Verdict,
                    PassedTests = s.PassedTests,
                    TotalTests = s.TotalTests,
                    RuntimeMs = s.RuntimeMs,
                    CreatedAt = s.CreatedAt
                })
                .Take(safeTake)
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);

            return items.AsReadOnly();
        }
    }
}
