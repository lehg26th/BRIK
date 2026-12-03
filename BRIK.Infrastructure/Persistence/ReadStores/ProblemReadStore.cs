using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Common;
using BRIK.Application.Problems;
using BRIK.Domain.Entities;
using BRIK.Domain.Enums;

namespace BRIK.Infrastructure.Persistence.ReadStores
{
    /// <summary>
    /// EF6 read-only query store for problems. Uses <c>AsNoTracking()</c> and SQL projections
    /// against mapped columns only (<c>SlugValue</c>, <c>Status</c>, <c>TestCaseSet</c>, <c>TagSet</c>),
    /// and never selects hidden test cases (BR-19).
    /// </summary>
    internal sealed class ProblemReadStore : IProblemReadStore
    {
        private readonly AppDbContext _db;

        public ProblemReadStore(AppDbContext db)
        {
            if (db == null) throw new ArgumentNullException("db");
            _db = db;
        }

        public PagedResult<ProblemListItemDto> Search(ProblemFilter filter, int skip, int take, int? userId)
        {
            var safeSkip = skip < 0 ? 0 : skip;
            var safeTake = ClampTake(take);

            var query = BuildFilteredQuery(filter, userId);
            var total = query.Count();
            if (total == 0)
                return new PagedResult<ProblemListItemDto>(Array.Empty<ProblemListItemDto>(), 0);

            var rows = ProjectListRows(query, safeSkip, safeTake, userId).ToList();
            return new PagedResult<ProblemListItemDto>(MapListItems(rows), total);
        }

        public async Task<PagedResult<ProblemListItemDto>> SearchAsync(
            ProblemFilter filter, int skip, int take, int? userId, CancellationToken cancellationToken)
        {
            var safeSkip = skip < 0 ? 0 : skip;
            var safeTake = ClampTake(take);

            var query = BuildFilteredQuery(filter, userId);
            var total = await query.CountAsync(cancellationToken);
            if (total == 0)
                return new PagedResult<ProblemListItemDto>(Array.Empty<ProblemListItemDto>(), 0);

            var rows = await ProjectListRows(query, safeSkip, safeTake, userId).ToListAsync(cancellationToken);
            return new PagedResult<ProblemListItemDto>(MapListItems(rows), total);
        }

        public async Task<ProblemDetailDto> GetDetailBySlugAsync(
            string slug, bool includeUnpublished, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(slug))
                throw new ArgumentException("Slug is required.", "slug");

            var normalizedSlug = slug.Trim().ToLowerInvariant();
            var query = _db.Problems.AsNoTracking().Where(p => p.SlugValue == normalizedSlug);
            if (!includeUnpublished)
                query = query.Where(p => p.Status == ProblemStatus.Published);

            var row = await query
                .Select(p => new DetailRow
                {
                    Id = p.Id,
                    Title = p.Title,
                    Slug = p.SlugValue,
                    Description = p.Description,
                    Difficulty = p.Difficulty,
                    FunctionSignature = p.FunctionSignature,
                    TimeLimitMs = p.TimeLimitMs,
                    MemoryLimitMb = p.MemoryLimitMb,
                    Status = p.Status,
                    Tags = p.TagSet.OrderBy(t => t.Name).Select(t => t.Name),
                    SampleTests = p.TestCaseSet
                        .Where(t => !t.IsHidden)
                        .OrderBy(t => t.Order)
                        .Select(t => new SampleTestDto
                        {
                            Order = t.Order,
                            Input = t.Input,
                            ExpectedOutput = t.ExpectedOutput
                        })
                })
                .FirstOrDefaultAsync(cancellationToken);

            if (row == null) return null;

            return new ProblemDetailDto
            {
                Id = row.Id,
                Title = row.Title,
                Slug = row.Slug,
                Description = row.Description,
                Difficulty = row.Difficulty,
                FunctionSignature = row.FunctionSignature,
                TimeLimitMs = row.TimeLimitMs,
                MemoryLimitMb = row.MemoryLimitMb,
                Status = row.Status,
                Tags = row.Tags.ToList().AsReadOnly(),
                SampleTests = row.SampleTests.ToList().AsReadOnly()
            };
        }

        private IQueryable<Problem> BuildFilteredQuery(ProblemFilter filter, int? userId)
        {
            var query = _db.Problems.AsNoTracking()
                .Where(p => p.Status == ProblemStatus.Published);

            if (filter == null) return query;

            if (filter.Difficulty.HasValue)
            {
                var difficulty = filter.Difficulty.Value;
                query = query.Where(p => p.Difficulty == difficulty);
            }

            if (!string.IsNullOrWhiteSpace(filter.Tag))
            {
                var tagName = filter.Tag.Trim();
                query = query.Where(p => p.TagSet.Any(t => t.Name == tagName));
            }

            if (!string.IsNullOrWhiteSpace(filter.Search))
            {
                var keyword = filter.Search.Trim();
                query = query.Where(p => p.Title.Contains(keyword));
            }

            if (filter.Progress.HasValue)
            {
                if (!userId.HasValue)
                {
                    if (filter.Progress.Value == ProblemProgressFilter.Solved
                        || filter.Progress.Value == ProblemProgressFilter.Attempted)
                    {
                        return query.Where(p => false);
                    }
                }
                else
                {
                    var uid = userId.Value;
                    switch (filter.Progress.Value)
                    {
                        case ProblemProgressFilter.Solved:
                            query = query.Where(p => _db.Submissions.Any(s =>
                                s.ProblemId == p.Id
                                && s.UserId == uid
                                && s.Kind == SubmissionKind.Submit
                                && s.Verdict == Verdict.Accepted));
                            break;
                        case ProblemProgressFilter.Attempted:
                            query = query.Where(p =>
                                _db.Submissions.Any(s =>
                                    s.ProblemId == p.Id
                                    && s.UserId == uid
                                    && s.Kind == SubmissionKind.Submit)
                                && !_db.Submissions.Any(s =>
                                    s.ProblemId == p.Id
                                    && s.UserId == uid
                                    && s.Kind == SubmissionKind.Submit
                                    && s.Verdict == Verdict.Accepted));
                            break;
                        case ProblemProgressFilter.None:
                            query = query.Where(p => !_db.Submissions.Any(s =>
                                s.ProblemId == p.Id
                                && s.UserId == uid
                                && s.Kind == SubmissionKind.Submit));
                            break;
                    }
                }
            }

            return query;
        }

        private IQueryable<SearchRow> ProjectListRows(IQueryable<Problem> query, int skip, int take, int? userId)
        {
            var hasUser = userId.HasValue;
            var uid = userId.GetValueOrDefault();

            return query
                .OrderBy(p => p.Id)
                .Skip(skip)
                .Take(take)
                .Select(p => new SearchRow
                {
                    Id = p.Id,
                    Title = p.Title,
                    Slug = p.SlugValue,
                    Difficulty = p.Difficulty,
                    Tags = p.TagSet.OrderBy(t => t.Name).Select(t => t.Name),
                    TotalSubmits = _db.Submissions.Count(s => s.ProblemId == p.Id && s.Kind == SubmissionKind.Submit),
                    AcceptedSubmits = _db.Submissions.Count(s =>
                        s.ProblemId == p.Id
                        && s.Kind == SubmissionKind.Submit
                        && s.Verdict == Verdict.Accepted),
                    UserHasAccepted = hasUser && _db.Submissions.Any(s =>
                        s.ProblemId == p.Id
                        && s.UserId == uid
                        && s.Kind == SubmissionKind.Submit
                        && s.Verdict == Verdict.Accepted),
                    UserHasSubmit = hasUser && _db.Submissions.Any(s =>
                        s.ProblemId == p.Id
                        && s.UserId == uid
                        && s.Kind == SubmissionKind.Submit)
                });
        }

        private static IReadOnlyList<ProblemListItemDto> MapListItems(List<SearchRow> rows)
        {
            var result = new List<ProblemListItemDto>(rows.Count);
            foreach (var row in rows)
            {
                result.Add(new ProblemListItemDto
                {
                    Id = row.Id,
                    Title = row.Title,
                    Slug = row.Slug,
                    Difficulty = row.Difficulty,
                    Tags = row.Tags.ToList().AsReadOnly(),
                    IsSolved = row.UserHasAccepted,
                    IsAttempted = !row.UserHasAccepted && row.UserHasSubmit,
                    AcceptanceRate = row.TotalSubmits == 0
                        ? 0.0
                        : (double)row.AcceptedSubmits / row.TotalSubmits
                });
            }
            return result.AsReadOnly();
        }

        private static int ClampTake(int take)
        {
            return Math.Min(Math.Max(take, 1), ProblemQueries.MaxPageSize);
        }

        private sealed class SearchRow
        {
            public int Id { get; set; }
            public string Title { get; set; }
            public string Slug { get; set; }
            public Difficulty Difficulty { get; set; }
            public IEnumerable<string> Tags { get; set; }
            public int TotalSubmits { get; set; }
            public int AcceptedSubmits { get; set; }
            public bool UserHasAccepted { get; set; }
            public bool UserHasSubmit { get; set; }
        }

        private sealed class DetailRow
        {
            public int Id { get; set; }
            public string Title { get; set; }
            public string Slug { get; set; }
            public string Description { get; set; }
            public Difficulty Difficulty { get; set; }
            public string FunctionSignature { get; set; }
            public int TimeLimitMs { get; set; }
            public int MemoryLimitMb { get; set; }
            public ProblemStatus Status { get; set; }
            public IEnumerable<string> Tags { get; set; }
            public IEnumerable<SampleTestDto> SampleTests { get; set; }
        }
    }
}
