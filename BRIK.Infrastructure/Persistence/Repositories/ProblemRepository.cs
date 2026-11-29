using System;
using System.Data.Entity;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using BRIK.Domain.Entities;
using BRIK.Domain.Enums;
using BRIK.Domain.Repositories;
using BRIK.Domain.ValueObjects;

namespace BRIK.Infrastructure.Persistence.Repositories
{
    /// <remarks>
    /// LINQ uses mapped columns only (SlugValue, Status): Slug, IsPublished... are ignored by the
    /// model and would throw NotSupportedException at run time.
    /// </remarks>
    internal sealed class ProblemRepository : IProblemRepository
    {
        private readonly AppDbContext _db;

        public ProblemRepository(AppDbContext db)
        {
            if (db == null) throw new ArgumentNullException("db");
            _db = db;
        }

        public Task<Problem> GetForUpdateAsync(int id, CancellationToken cancellationToken)
        {
            return WholeAggregate().FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        }

        public Task<Problem> GetBySlugAsync(Slug slug, CancellationToken cancellationToken)
        {
            if (slug == null) return Task.FromResult<Problem>(null);

            var value = slug.Value;
            return WholeAggregate().FirstOrDefaultAsync(p => p.SlugValue == value, cancellationToken);
        }

        public Task<bool> ExistsBySlugAsync(Slug slug, int? excludeProblemId, CancellationToken cancellationToken)
        {
            if (slug == null) throw new ArgumentNullException("slug");

            var value = slug.Value;
            var query = _db.Problems.Where(p => p.SlugValue == value);
            if (excludeProblemId.HasValue)
            {
                var excludedId = excludeProblemId.Value;
                query = query.Where(p => p.Id != excludedId);
            }
            return query.AnyAsync(cancellationToken);
        }

        public Task<bool> IsPublishedAsync(int id, CancellationToken cancellationToken)
        {
            return _db.Problems.AnyAsync(p => p.Id == id && p.Status == ProblemStatus.Published, cancellationToken);
        }

        public void Add(Problem problem)
        {
            if (problem == null) throw new ArgumentNullException("problem");
            _db.Problems.Add(problem);
        }

        public void DeleteTestCase(TestCase testCase)
        {
            if (testCase == null) throw new ArgumentNullException("testCase");

            // TestCase has no public DbSet (only reachable through Problem); Set<T>() stays inside Infrastructure.
            _db.Set<TestCase>().Remove(testCase);
        }

        /// <summary>Problem + all test cases + tags, tracked, so every Problem method sees the full state.</summary>
        private IQueryable<Problem> WholeAggregate()
        {
            return _db.Problems
                      .Include(p => p.TestCaseSet)
                      .Include(p => p.TagSet);
        }
    }
}
