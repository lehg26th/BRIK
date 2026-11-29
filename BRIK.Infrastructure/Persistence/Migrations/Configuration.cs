using System.Data.Entity.Migrations;
using BRIK.Infrastructure.Persistence.Seed;

namespace BRIK.Infrastructure.Persistence.Migrations
{
    internal sealed class Configuration : DbMigrationsConfiguration<AppDbContext>
    {
        public Configuration()
        {
            AutomaticMigrationsEnabled = false;
            AutomaticMigrationDataLossAllowed = false;
            MigrationsDirectory = @"Persistence\Migrations";
            MigrationsNamespace = "BRIK.Infrastructure.Persistence.Migrations";
            ContextKey = "BRIK.Infrastructure.Persistence.AppDbContext";
        }

        /// <summary>Runs after every Update-Database; DbSeeder is idempotent.</summary>
        protected override void Seed(AppDbContext context)
        {
            DbSeeder.Seed(context, DbSeeder.SeedTimestampUtc);
        }
    }
}
