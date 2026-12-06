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
    /// EF6 read-only query store for Admin tag listing with problem usage counts (F-41).
    /// </summary>
    internal sealed class EfAdminTagReadStore : IAdminTagReadStore
    {
        private readonly AppDbContext _db;

        public EfAdminTagReadStore(AppDbContext db)
        {
            if (db == null) throw new ArgumentNullException("db");
            _db = db;
        }

        public async Task<IReadOnlyList<AdminTagListItemDto>> GetTagsAsync(CancellationToken cancellationToken)
        {
            List<TagRow> rows = await _db.Tags
                .AsNoTracking()
                .OrderBy(t => t.Name)
                .Select(t => new TagRow
                {
                    Id = t.Id,
                    Name = t.Name,
                    ProblemTitles = _db.Problems
                        .Where(p => p.TagSet.Any(pt => pt.Id == t.Id))
                        .OrderBy(p => p.Id)
                        .Select(p => p.Title),
                    CreatedAt = t.CreatedAt
                })
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);

            List<AdminTagListItemDto> tags = rows
                .Select(r =>
                {
                    List<string> titles = r.ProblemTitles != null
                        ? r.ProblemTitles.ToList()
                        : new List<string>();
                    return new AdminTagListItemDto
                    {
                        Id = r.Id,
                        Name = r.Name,
                        ProblemCount = titles.Count,
                        ProblemTitles = titles.AsReadOnly(),
                        CreatedAt = r.CreatedAt
                    };
                })
                .ToList();

            return tags.AsReadOnly();
        }

        private sealed class TagRow
        {
            public int Id { get; set; }
            public string Name { get; set; }
            public IEnumerable<string> ProblemTitles { get; set; }
            public DateTime CreatedAt { get; set; }
        }
    }
}
