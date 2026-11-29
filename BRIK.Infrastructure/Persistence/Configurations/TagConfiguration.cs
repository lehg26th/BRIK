using System.ComponentModel.DataAnnotations.Schema;
using System.Data.Entity.ModelConfiguration;
using BRIK.Domain.Entities;

namespace BRIK.Infrastructure.Persistence.Configurations
{
    internal sealed class TagConfiguration : EntityTypeConfiguration<Tag>
    {
        public TagConfiguration()
        {
            ToTable("Tags");
            HasKey(t => t.Id);
            Property(t => t.Id).HasDatabaseGeneratedOption(DatabaseGeneratedOption.Identity);

            Property(t => t.Name).IsRequired().HasMaxLength(Tag.MaxNameLength);
            HasIndex(t => t.Name).IsUnique();

            Ignore(t => t.IsTransient);
            Ignore(t => t.DomainEvents);
        }
    }
}
