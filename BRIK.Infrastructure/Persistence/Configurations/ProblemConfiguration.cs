using System.ComponentModel.DataAnnotations.Schema;
using System.Data.Entity.ModelConfiguration;
using BRIK.Domain.Entities;

namespace BRIK.Infrastructure.Persistence.Configurations
{
    internal sealed class ProblemConfiguration : EntityTypeConfiguration<Problem>
    {
        public ProblemConfiguration()
        {
            ToTable("Problems");
            HasKey(p => p.Id);
            Property(p => p.Id).HasDatabaseGeneratedOption(DatabaseGeneratedOption.Identity);

            Property(p => p.Title).IsRequired().HasMaxLength(Problem.MaxTitleLength);

            // Slug value object is persisted through the internal SlugValue property (InternalsVisibleTo).
            Property(p => p.SlugValue).HasColumnName("Slug").IsRequired().HasMaxLength(Problem.MaxSlugLength);
            HasIndex(p => p.SlugValue).IsUnique();   // BR-01

            Property(p => p.Description).IsRequired().IsMaxLength();
            Property(p => p.FunctionSignature).IsRequired().HasMaxLength(Problem.MaxFunctionSignatureLength);

            // Aggregate-owned test cases: required FK, deleted with the problem.
            HasMany(p => p.TestCaseSet)
                .WithRequired()
                .HasForeignKey(t => t.ProblemId)
                .WillCascadeOnDelete(true);

            // Reference to the Tag aggregate through the ProblemTags join table (no join entity).
            HasMany(p => p.TagSet)
                .WithMany()
                .Map(m => m.ToTable("ProblemTags").MapLeftKey("ProblemId").MapRightKey("TagId"));

            // Computed / non-persisted members.
            Ignore(p => p.Slug);
            Ignore(p => p.TestCases);
            Ignore(p => p.SampleTests);
            Ignore(p => p.Tags);
            Ignore(p => p.IsPublished);
            Ignore(p => p.SampleTestCount);
            Ignore(p => p.HiddenTestCount);
            Ignore(p => p.HasRequiredTests);
            Ignore(p => p.IsTransient);
            Ignore(p => p.DomainEvents);
        }
    }
}
