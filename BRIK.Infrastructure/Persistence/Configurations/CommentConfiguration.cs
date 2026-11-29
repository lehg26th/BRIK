using System.ComponentModel.DataAnnotations.Schema;
using System.Data.Entity.ModelConfiguration;
using BRIK.Domain.Entities;

namespace BRIK.Infrastructure.Persistence.Configurations
{
    /// <summary>
    /// ProblemId/AuthorId/ParentId have no navigation properties; their foreign keys
    /// (no cascade) are added explicitly in the migration.
    /// </summary>
    internal sealed class CommentConfiguration : EntityTypeConfiguration<Comment>
    {
        public CommentConfiguration()
        {
            ToTable("Comments");
            HasKey(c => c.Id);
            Property(c => c.Id).HasDatabaseGeneratedOption(DatabaseGeneratedOption.Identity);

            Property(c => c.Body).IsRequired().HasMaxLength(Comment.MaxBodyLength);

            HasIndex(c => new { c.ProblemId, c.CreatedAt });   // comments of a problem, by time
            HasIndex(c => c.AuthorId);
            HasIndex(c => c.ParentId);

            Ignore(c => c.IsReply);
            Ignore(c => c.IsTransient);
            Ignore(c => c.DomainEvents);
        }
    }
}
