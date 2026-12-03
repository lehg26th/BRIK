using System;
using System.Data.Entity;
using System.Linq;
using BRIK.Domain.Entities;
using BRIK.Domain.Enums;
using BRIK.Infrastructure.Persistence.Seed;
using BRIK.Infrastructure.Security;
using Xunit;

namespace BRIK.Tests.Infrastructure.Persistence
{
    /// <summary>Uses its own database so counts are exact (the shared one is filled by other tests).</summary>
    [Trait("Category", "Database")]
    public class SeederTests : IDisposable
    {
        private readonly TestDatabase _database = new TestDatabase();

        public void Dispose()
        {
            _database.Dispose();
        }

        [Fact]
        public void Migration_RunsSeedHook_AndSeederIsIdempotentAcrossRepeatedRuns()
        {
            // The migration's Seed() already ran once during TestDatabase construction. Run it twice more.
            _database.RunSeeder();
            _database.RunSeeder();

            using (var db = _database.CreateContext())
            {
                Assert.Equal(27, db.Problems.Count());
                Assert.Equal(12, db.Tags.Count());
                Assert.Equal(135, db.Set<TestCase>().Count());
                Assert.Equal(65, db.Database.SqlQuery<int>("SELECT COUNT(*) FROM dbo.ProblemTags").Single());
                Assert.Equal(0, db.Users.Count());
            }
        }

        [Fact]
        public void Seed_ProducesPublishedProblemsWithSampleAndHiddenTests()
        {
            using (var db = _database.CreateContext())
            {
                var problems = db.Problems.Include(p => p.TestCaseSet).Include(p => p.TagSet).ToList();

                Assert.Equal(27, problems.Count);
                var published = problems.Where(p => p.Status == ProblemStatus.Published).ToList();
                Assert.Equal(26, published.Count);
                Assert.All(published, p =>
                {
                    Assert.True(p.HasRequiredTests);
                    Assert.NotEmpty(p.Tags);
                });
                Assert.Contains(problems, p => p.Slug.Value == "longest-valid-parentheses" && p.Status == ProblemStatus.Draft);
                Assert.Contains(problems, p => p.Slug.Value == "two-sum" && p.TestCases.Count == 5);
            }
        }

        [Fact]
        public void SeedAdmin_CreatesAdminOnceWhenPasswordProvided_AndSkipsWhenEmpty()
        {
            using (var db = _database.CreateContext())
            {
                Assert.False(DbSeeder.SeedAdmin(db, "   ", DbSeeder.SeedTimestampUtc));
                Assert.True(DbSeeder.SeedAdmin(db, "AdminSecret#2026", DbSeeder.SeedTimestampUtc));
                db.SaveChanges();

                Assert.False(DbSeeder.SeedAdmin(db, "AdminSecret#2026", DbSeeder.SeedTimestampUtc));
                db.SaveChanges();

                var admins = db.Users.Where(u => u.Role == Role.Admin).ToList();
                Assert.Single(admins);
                Assert.Equal(DbSeeder.DefaultAdminUserName, admins[0].UserName);
                Assert.True(new Pbkdf2PasswordHasher().Verify("AdminSecret#2026", admins[0].PasswordHash));
            }
        }
    }
}
