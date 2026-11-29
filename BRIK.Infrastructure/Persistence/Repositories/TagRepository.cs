using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using BRIK.Domain.Entities;
using BRIK.Domain.Repositories;

namespace BRIK.Infrastructure.Persistence.Repositories
{
    /// <remarks>
    /// Tags are always returned tracked by the shared scoped context: a tag loaded elsewhere
    /// (AsNoTracking / another context) and attached to a Problem would be INSERTed as a new tag.
    /// </remarks>
    internal sealed class TagRepository : ITagRepository
    {
        private readonly AppDbContext _db;

        public TagRepository(AppDbContext db)
        {
            if (db == null) throw new ArgumentNullException("db");
            _db = db;
        }

        public Task<Tag> GetByIdAsync(int id, CancellationToken cancellationToken)
        {
            return _db.Tags.FirstOrDefaultAsync(t => t.Id == id, cancellationToken);
        }

        public async Task<IReadOnlyList<Tag>> GetByIdsAsync(IEnumerable<int> ids, CancellationToken cancellationToken)
        {
            var wanted = (ids ?? Enumerable.Empty<int>()).Where(id => id > 0).Distinct().ToList();
            if (wanted.Count == 0) return new List<Tag>();

            return await _db.Tags.Where(t => wanted.Contains(t.Id)).ToListAsync(cancellationToken);
        }

        public async Task<IReadOnlyList<Tag>> GetAllAsync(CancellationToken cancellationToken)
        {
            return await _db.Tags.OrderBy(t => t.Name).ToListAsync(cancellationToken);
        }

        public Task<bool> ExistsByNameAsync(string name, int? excludeTagId, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(name)) return Task.FromResult(false);

            var trimmed = name.Trim();   // same normalization as Tag.Name
            var query = _db.Tags.Where(t => t.Name == trimmed);
            if (excludeTagId.HasValue)
            {
                var excludedId = excludeTagId.Value;
                query = query.Where(t => t.Id != excludedId);
            }
            return query.AnyAsync(cancellationToken);
        }

        public void Add(Tag tag)
        {
            if (tag == null) throw new ArgumentNullException("tag");
            _db.Tags.Add(tag);
        }

        public void Remove(Tag tag)
        {
            if (tag == null) throw new ArgumentNullException("tag");
            _db.Tags.Remove(tag);
        }
    }
}
