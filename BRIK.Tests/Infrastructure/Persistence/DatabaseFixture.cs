using System;
using System.Data.Entity.Infrastructure;
using BRIK.Domain.Entities;
using BRIK.Domain.Enums;
using BRIK.Domain.ValueObjects;
using BRIK.Infrastructure.Persistence;
using Xunit;

namespace BRIK.Tests.Infrastructure.Persistence
{
    /// <summary>One migrated LocalDB database shared by all classes in the "Database" collection.</summary>
    public sealed class DatabaseFixture : IDisposable
    {
        /// <summary>Fixed UTC time; the fraction exercises datetime2(7) precision.</summary>
        public static readonly DateTime Now = new DateTime(2026, 3, 4, 5, 6, 7, DateTimeKind.Utc).AddTicks(1234567 % 10000000);

        public DatabaseFixture()
        {
            Database = new TestDatabase();
        }

        public TestDatabase Database { get; private set; }

        public AppDbContext CreateContext()
        {
            return Database.CreateContext();
        }

        public static string Unique(string prefix)
        {
            return prefix + Guid.NewGuid().ToString("N").Substring(0, 12);
        }

        public static User NewUser()
        {
            var name = Unique("u");
            return User.Register(name, name + "@example.com", "hash-" + name, Now);
        }

        public static Problem NewProblem(string slug = null)
        {
            return Problem.Create("Title " + Guid.NewGuid().ToString("N"),
                Slug.Create(slug ?? Unique("p-")),
                "Description **markdown** with unicode: tiếng Việt",
                Difficulty.Medium,
                "{\"name\":\"f\",\"params\":[],\"returns\":\"int\"}",
                1500, 128, Now);
        }

        public int SaveUser(User user)
        {
            using (var db = CreateContext())
            {
                db.Users.Add(user);
                db.SaveChanges();
                return user.Id;
            }
        }

        public int SaveProblem(Problem problem)
        {
            using (var db = CreateContext())
            {
                db.Problems.Add(problem);
                db.SaveChanges();
                return problem.Id;
            }
        }

        public void Dispose()
        {
            Database.Dispose();
        }
    }

    [CollectionDefinition(Name)]
    public class DatabaseCollection : ICollectionFixture<DatabaseFixture>
    {
        public const string Name = "Database";
    }
}
