using System.ComponentModel.DataAnnotations.Schema;
using System.Data.Entity.ModelConfiguration;
using BRIK.Domain.Entities;

namespace BRIK.Infrastructure.Persistence.Configurations
{
    internal sealed class TestCaseConfiguration : EntityTypeConfiguration<TestCase>
    {
        public TestCaseConfiguration()
        {
            ToTable("TestCases");
            HasKey(t => t.Id);
            Property(t => t.Id).HasDatabaseGeneratedOption(DatabaseGeneratedOption.Identity);

            // Stored verbatim, no own length limit (BR-03, BR-03c).
            Property(t => t.Input).IsRequired().IsMaxLength();
            Property(t => t.ExpectedOutput).IsRequired().IsMaxLength();

            HasIndex(t => new { t.ProblemId, t.Order }).IsUnique();   // BR-18

            Ignore(t => t.IsSample);
            Ignore(t => t.IsTransient);
            Ignore(t => t.DomainEvents);
        }
    }
}
