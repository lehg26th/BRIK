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
    /// EF6 read-only query store for Admin problem listing (F-16) and edit form loading (F-17).
    /// Never projects test case input/expected output (BR-19).
    /// </summary>
    internal sealed class EfAdminProblemReadStore : IAdminProblemReadStore
    {
        private readonly AppDbContext _db;

        public EfAdminProblemReadStore(AppDbContext db)
        {
            if (db == null) throw new ArgumentNullException("db");
            _db = db;
        }

        public async Task<IReadOnlyList<AdminProblemListItemDto>> GetProblemsAsync(CancellationToken cancellationToken)
        {
            List<AdminProblemListItemDto> items = await _db.Problems
                .AsNoTracking()
                .OrderBy(p => p.Id)
                .Select(p => new AdminProblemListItemDto
                {
                    Id = p.Id,
                    Title = p.Title,
                    Slug = p.SlugValue,
                    Difficulty = p.Difficulty,
                    Status = p.Status,
                    SampleTestCount = p.TestCaseSet.Count(t => !t.IsHidden),
                    HiddenTestCount = p.TestCaseSet.Count(t => t.IsHidden)
                })
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);

            return items.AsReadOnly();
        }

        public async Task<AdminProblemEditDto> GetForEditAsync(int id, CancellationToken cancellationToken)
        {
            EditRow row = await _db.Problems
                .AsNoTracking()
                .Where(p => p.Id == id)
                .Select(p => new EditRow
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
                    SelectedTagIds = p.TagSet.OrderBy(t => t.Id).Select(t => t.Id)
                })
                .FirstOrDefaultAsync(cancellationToken)
                .ConfigureAwait(false);

            if (row == null)
            {
                return null;
            }

            return new AdminProblemEditDto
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
                SelectedTagIds = row.SelectedTagIds.ToList().AsReadOnly()
            };
        }

        private sealed class EditRow
        {
            public int Id { get; set; }
            public string Title { get; set; }
            public string Slug { get; set; }
            public string Description { get; set; }
            public Domain.Enums.Difficulty Difficulty { get; set; }
            public string FunctionSignature { get; set; }
            public int TimeLimitMs { get; set; }
            public int MemoryLimitMb { get; set; }
            public Domain.Enums.ProblemStatus Status { get; set; }
            public IEnumerable<int> SelectedTagIds { get; set; }
        }
    }
}
