using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Abstractions;
using BRIK.Application.Statistics;
using BRIK.Domain.Enums;

namespace BRIK.Infrastructure.Persistence.ReadStores
{
    /// <summary>
    /// EF6 read-only query store for aggregate platform statistics displayed on the home page.
    /// </summary>
    internal sealed class EfStatsReadStore : IStatsReadStore
    {
        private static readonly IReadOnlyList<string> LanguageNames = new[] { "C#", "Python 3", "C++17" };

        private readonly AppDbContext _db;

        public EfStatsReadStore(AppDbContext db)
        {
            if (db == null) throw new ArgumentNullException("db");
            _db = db;
        }

        public async Task<SiteStatsDto> GetSiteStatsAsync(CancellationToken cancellationToken)
        {
            var counts = await _db.Problems
                .AsNoTracking()
                .Where(p => p.Status == ProblemStatus.Published)
                .GroupBy(p => p.Difficulty)
                .Select(g => new { Difficulty = g.Key, Count = g.Count() })
                .ToListAsync(cancellationToken);

            int judged = await _db.Submissions
                .AsNoTracking()
                .CountAsync(s => s.Kind == SubmissionKind.Submit && s.Status == SubmissionStatus.Completed, cancellationToken);

            int ranked = await _db.Submissions
                .AsNoTracking()
                .Where(s => s.Kind == SubmissionKind.Submit && s.Verdict == Verdict.Accepted)
                .Join(
                    _db.Problems.Where(p => p.Status == ProblemStatus.Published),
                    s => s.ProblemId,
                    p => p.Id,
                    (s, p) => s.UserId)
                .Distinct()
                .CountAsync(cancellationToken);

            return new SiteStatsDto
            {
                TotalProblems = counts.Sum(c => c.Count),
                EasyProblems = counts.Where(c => c.Difficulty == Difficulty.Easy).Sum(c => c.Count),
                MediumProblems = counts.Where(c => c.Difficulty == Difficulty.Medium).Sum(c => c.Count),
                HardProblems = counts.Where(c => c.Difficulty == Difficulty.Hard).Sum(c => c.Count),
                Languages = LanguageNames,
                JudgedSubmissions = judged,
                RankedUsers = ranked
            };
        }
    }
}
