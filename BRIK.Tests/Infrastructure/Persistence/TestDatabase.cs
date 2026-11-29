using System;
using System.Data.Entity.Infrastructure;
using System.Data.Entity.Migrations;
using System.Data.SqlClient;
using BRIK.Infrastructure.Persistence;
using BRIK.Infrastructure.Persistence.Migrations;
using BRIK.Infrastructure.Persistence.Seed;

namespace BRIK.Tests.Infrastructure.Persistence
{
    /// <summary>
    /// A throw-away LocalDB database created by the real EF6 migrations (including the real seed hook).
    /// Never touches the developer's "BRIK" database: the name is always BRIK_Tests_&lt;guid&gt;.
    /// </summary>
    public sealed class TestDatabase : IDisposable
    {
        private const string Server = @"(localdb)\MSSQLLocalDB";

        public TestDatabase()
        {
            Name = "BRIK_Tests_" + Guid.NewGuid().ToString("N");
            ConnectionString = BuildConnectionString(Name);
            Migrate();
        }

        public string Name { get; private set; }
        public string ConnectionString { get; private set; }

        public AppDbContext CreateContext()
        {
            return new AppDbContext(ConnectionString);
        }

        /// <summary>Runs the real (idempotent) seeder with its fixed timestamp.</summary>
        public void RunSeeder()
        {
            using (var db = CreateContext())
            {
                DbSeeder.Seed(db, DbSeeder.SeedTimestampUtc);
            }
        }

        private void Migrate()
        {
            var config = new Configuration();
            config.TargetDatabase = new DbConnectionInfo(ConnectionString, "System.Data.SqlClient");
            new DbMigrator(config).Update();
        }

        public void Dispose()
        {
            SqlConnection.ClearAllPools();
            var master = BuildConnectionString("master");
            using (var connection = new SqlConnection(master))
            {
                connection.Open();
                var sql = "IF DB_ID(N'" + Name + "') IS NOT NULL BEGIN " +
                          "ALTER DATABASE [" + Name + "] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; " +
                          "DROP DATABASE [" + Name + "]; END";
                using (var command = new SqlCommand(sql, connection))
                {
                    command.ExecuteNonQuery();
                }
            }
        }

        private static string BuildConnectionString(string database)
        {
            return "Data Source=" + Server + ";Initial Catalog=" + database + ";Integrated Security=True;Connect Timeout=30";
        }
    }
}
