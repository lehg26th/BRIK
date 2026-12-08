using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Abstractions;
using BRIK.Application.Submissions;
using BRIK.Domain.Enums;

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

        public async Task<SubmissionDetailDto> GetDetailByIdAsync(
            int id,
            bool includeSourceCode,
            CancellationToken cancellationToken)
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
                    s.CreatedAt,
                    s.JudgedAt
                })
                .FirstOrDefaultAsync(cancellationToken)
                .ConfigureAwait(false);

            if (row == null)
            {
                return null;
            }

            // Source code is nvarchar(max); the polling refresh does not need it, so it is read
            // with a separate, small query only when the caller asks for it (first page load).
            string sourceCode = null;
            if (includeSourceCode)
            {
                sourceCode = await _db.Submissions.AsNoTracking()
                    .Where(s => s.Id == id)
                    .Select(s => s.SourceCode)
                    .FirstOrDefaultAsync(cancellationToken)
                    .ConfigureAwait(false);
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
                sourceCode,
                row.CreatedAt,
                row.JudgedAt);
        }

        public async Task<RuntimeRankCounts> CountAcceptedRuntimeRankAsync(
            int excludeSubmissionId,
            int problemId,
            Language language,
            int runtimeMs,
            CancellationToken cancellationToken)
        {
            // One round trip: group the filtered set by a constant and take two counts.
            // Keep the filter in sync with RuntimePercentile.IsEligible (Application).
            var counts = await _db.Submissions.AsNoTracking()
                .Where(s => s.ProblemId == problemId
                    && s.Language == language
                    && s.Kind == SubmissionKind.Submit
                    && s.Status == SubmissionStatus.Completed
                    && s.Verdict == Verdict.Accepted
                    && s.RuntimeMs != null
                    && s.Id != excludeSubmissionId)
                .GroupBy(s => 1)
                .Select(g => new
                {
                    Others = g.Count(),
                    Slower = g.Count(s => s.RuntimeMs > runtimeMs)
                })
                .FirstOrDefaultAsync(cancellationToken)
                .ConfigureAwait(false);

            return counts == null
                ? RuntimeRankCounts.Empty
                : new RuntimeRankCounts(counts.Slower, counts.Others);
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
                    && s.Kind == SubmissionKind.Submit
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
