using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Abstractions;
using BRIK.Application.Submissions;

namespace BRIK.Infrastructure.Persistence.ReadStores
{
    internal sealed class EfSubmissionReadStore : ISubmissionReadStore
    {
        private readonly AppDbContext _db;

        public EfSubmissionReadStore(AppDbContext db)
        {
            if (db == null) throw new ArgumentNullException("db");
            _db = db;
        }

        public async Task<SubmissionDetailDto> GetDetailByIdAsync(int id, CancellationToken cancellationToken)
        {
            var row = await (
                from s in _db.Submissions.AsNoTracking()
                join p in _db.Problems.AsNoTracking() on s.ProblemId equals p.Id
                join u in _db.Users.AsNoTracking() on s.UserId equals u.Id
                where s.Id == id
                select new
                {
                    s.Id,
                    s.UserId,
                    u.UserName,
                    s.ProblemId,
                    ProblemTitle = p.Title,
                    ProblemSlug = p.SlugValue,
                    s.Language,
                    s.Kind,
                    s.Status,
                    s.Verdict,
                    s.PassedTests,
                    s.TotalTests,
                    s.RuntimeMs,
                    s.FailedSampleOrder,
                    s.CompileOutput,
                    s.SourceCode,
                    s.CreatedAt,
                    s.JudgedAt
                })
                .FirstOrDefaultAsync(cancellationToken)
                .ConfigureAwait(false);

            if (row == null)
            {
                return null;
            }

            return new SubmissionDetailDto(
                row.Id,
                row.UserId,
                row.UserName,
                row.ProblemId,
                row.ProblemTitle,
                row.ProblemSlug,
                row.Language,
                row.Kind,
                row.Status,
                row.Verdict,
                row.PassedTests,
                row.TotalTests,
                row.RuntimeMs,
                row.FailedSampleOrder,
                row.CompileOutput,
                row.SourceCode,
                row.CreatedAt,
                row.JudgedAt);
        }

        public async Task<IReadOnlyList<UserSubmissionItemDto>> GetUserSubmissionsAsync(
            int userId,
            int take,
            CancellationToken cancellationToken)
        {
            int safeTake = take < 1 ? 100 : take;

            var rows = await (
                from s in _db.Submissions.AsNoTracking()
                join p in _db.Problems.AsNoTracking() on s.ProblemId equals p.Id
                where s.UserId == userId
                orderby s.CreatedAt descending, s.Id descending
                select new
                {
                    s.Id,
                    s.ProblemId,
                    ProblemTitle = p.Title,
                    ProblemSlug = p.SlugValue,
                    s.Language,
                    s.Kind,
                    s.Status,
                    s.Verdict,
                    s.PassedTests,
                    s.TotalTests,
                    s.RuntimeMs,
                    s.CreatedAt
                })
                .Take(safeTake)
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);

            return rows
                .Select(r => new UserSubmissionItemDto(
                    r.Id,
                    r.ProblemId,
                    r.ProblemTitle,
                    r.ProblemSlug,
                    r.Language,
                    r.Kind,
                    r.Status,
                    r.Verdict,
                    r.PassedTests,
                    r.TotalTests,
                    r.RuntimeMs,
                    r.CreatedAt))
                .ToList()
                .AsReadOnly();
        }
    }
}
