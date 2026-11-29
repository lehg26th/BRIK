using System.ComponentModel.DataAnnotations.Schema;
using System.Data.Entity.ModelConfiguration;
using BRIK.Domain.Entities;

namespace BRIK.Infrastructure.Persistence.Configurations
{
    /// <summary>
    /// UserId/ProblemId reference other aggregates without navigation properties, so EF6 cannot
    /// generate those foreign keys; they are added explicitly in the migration (cascadeDelete: false).
    /// </summary>
    internal sealed class SubmissionConfiguration : EntityTypeConfiguration<Submission>
    {
        public SubmissionConfiguration()
        {
            ToTable("Submissions");
            HasKey(s => s.Id);
            Property(s => s.Id).HasDatabaseGeneratedOption(DatabaseGeneratedOption.Identity);

            // MaxSourceLength (65,536) exceeds nvarchar(4000), so the column is nvarchar(max);
            // the limit itself is enforced in Domain (BR-04).
            Property(s => s.SourceCode).IsRequired().IsMaxLength();
            Property(s => s.CompileOutput).IsOptional().HasMaxLength(Submission.MaxCompileOutputLength);

            // Optimistic concurrency: only one worker can claim a Pending job (F-24).
            Property(s => s.RowVersion).IsRowVersion();

            HasIndex(s => new { s.UserId, s.CreatedAt });   // history per user
            HasIndex(s => new { s.ProblemId, s.Verdict });  // statistics per problem
            HasIndex(s => new { s.Status, s.Id });          // worker polling

            Ignore(s => s.IsCompleted);
            Ignore(s => s.IsAccepted);
            Ignore(s => s.CountsTowardStatistics);
            Ignore(s => s.IsTransient);
            Ignore(s => s.DomainEvents);
        }
    }
}
