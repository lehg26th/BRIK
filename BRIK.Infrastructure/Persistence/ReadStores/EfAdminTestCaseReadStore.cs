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
    /// Admin-only EF6 read store that projects full test cases (sample + hidden) ordered by Order (F-19, BR-19).
    /// </summary>
    internal sealed class EfAdminTestCaseReadStore : IAdminTestCaseReadStore
    {
        private readonly AppDbContext _db;

        public EfAdminTestCaseReadStore(AppDbContext db)
        {
            if (db == null) throw new ArgumentNullException("db");
            _db = db;
        }

        public async Task<AdminProblemTestCasesDto> GetProblemTestCasesAsync(int problemId, CancellationToken cancellationToken)
        {
            ProblemRow row = await _db.Problems
                .AsNoTracking()
                .Where(p => p.Id == problemId)
                .Select(p => new ProblemRow
                {
                    Id = p.Id,
                    Title = p.Title,
                    Slug = p.SlugValue,
                    Status = p.Status,
                    FunctionSignature = p.FunctionSignature,
                    TestCases = p.TestCaseSet
                        .OrderBy(t => t.Order)
                        .ThenBy(t => t.Id)
                        .Select(t => new AdminTestCaseItemDto
                        {
                            Id = t.Id,
                            Order = t.Order,
                            Input = t.Input,
                            ExpectedOutput = t.ExpectedOutput,
                            IsHidden = t.IsHidden,
                            CreatedAt = t.CreatedAt
                        })
                })
                .FirstOrDefaultAsync(cancellationToken)
                .ConfigureAwait(false);

            if (row == null)
            {
                return null;
            }

            List<AdminTestCaseItemDto> items = row.TestCases.ToList();
            int sampleCount = items.Count(t => !t.IsHidden);
            int hiddenCount = items.Count - sampleCount;

            return new AdminProblemTestCasesDto
            {
                ProblemId = row.Id,
                ProblemTitle = row.Title,
                ProblemSlug = row.Slug,
                ProblemStatus = row.Status,
                FunctionSignature = row.FunctionSignature,
                SampleCount = sampleCount,
                HiddenCount = hiddenCount,
                TestCases = items.AsReadOnly()
            };
        }

        private sealed class ProblemRow
        {
            public int Id { get; set; }
            public string Title { get; set; }
            public string Slug { get; set; }
            public ProblemStatus Status { get; set; }
            public string FunctionSignature { get; set; }
            public IEnumerable<AdminTestCaseItemDto> TestCases { get; set; }
        }
    }
}
