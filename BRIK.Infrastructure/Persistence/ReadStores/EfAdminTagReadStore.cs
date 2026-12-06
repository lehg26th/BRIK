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
            List<AdminTagListItemDto> tags = await _db.Tags
                .AsNoTracking()
                .OrderBy(t => t.Name)
                .Select(t => new AdminTagListItemDto
                {
                    Id = t.Id,
                    Name = t.Name,
                    ProblemCount = _db.Problems.Count(p => p.TagSet.Any(pt => pt.Id == t.Id)),
                    CreatedAt = t.CreatedAt
                })
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);

            return tags.AsReadOnly();
        }
    }
}
