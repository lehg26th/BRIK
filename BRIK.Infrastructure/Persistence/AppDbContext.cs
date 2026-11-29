using System;
using System.Data.Entity;
using System.Data.Entity.ModelConfiguration.Conventions;
using BRIK.Domain.Entities;

namespace BRIK.Infrastructure.Persistence
{
    /// <summary>
    /// EF6 context for BRIK. Schema is managed only by Code First Migrations
    /// (Persistence/Migrations); no database initializer runs at startup.
    /// Wrapped by <see cref="UnitOfWork"/> and the repositories in Persistence/Repositories (one instance per DI scope).
    /// </summary>
    public class AppDbContext : DbContext
    {
        public const string DefaultConnectionName = "Default";

        static AppDbContext()
        {
            // Never create/alter the database implicitly; only migrations change the schema.
            Database.SetInitializer<AppDbContext>(null);
        }

        /// <summary>Design-time / migrations constructor: uses connection string "Default".</summary>
        public AppDbContext()
            : this("name=" + DefaultConnectionName)
        {
        }

        public AppDbContext(string nameOrConnectionString)
            : base(nameOrConnectionString)
        {
            // Explicit Include/projection only: avoids hidden N+1 queries.
            Configuration.LazyLoadingEnabled = false;
            Configuration.ProxyCreationEnabled = false;
        }

        public DbSet<User> Users { get; set; }
        public DbSet<Problem> Problems { get; set; }
        public DbSet<Tag> Tags { get; set; }
        public DbSet<Submission> Submissions { get; set; }
        public DbSet<Comment> Comments { get; set; }

        protected override void OnModelCreating(DbModelBuilder modelBuilder)
        {
            modelBuilder.Conventions.Remove<PluralizingTableNameConvention>();

            // All times are UTC; datetime2 avoids the datetime range/precision issues.
            modelBuilder.Properties<DateTime>().Configure(c => c.HasColumnType("datetime2"));

            modelBuilder.Configurations.AddFromAssembly(typeof(AppDbContext).Assembly);
        }
    }
}
