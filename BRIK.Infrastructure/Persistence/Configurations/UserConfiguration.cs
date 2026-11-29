using System.ComponentModel.DataAnnotations.Schema;
using System.Data.Entity.ModelConfiguration;
using BRIK.Domain.Entities;

namespace BRIK.Infrastructure.Persistence.Configurations
{
    internal sealed class UserConfiguration : EntityTypeConfiguration<User>
    {
        public UserConfiguration()
        {
            ToTable("Users");
            HasKey(u => u.Id);
            Property(u => u.Id).HasDatabaseGeneratedOption(DatabaseGeneratedOption.Identity);

            Property(u => u.UserName).IsRequired().HasMaxLength(User.MaxUserNameLength);
            Property(u => u.Email).IsRequired().HasMaxLength(User.MaxEmailLength);
            Property(u => u.PasswordHash).IsRequired().HasMaxLength(User.MaxPasswordHashLength);

            HasIndex(u => u.UserName).IsUnique();   // BR-02
            HasIndex(u => u.Email).IsUnique();      // BR-02

            Ignore(u => u.IsAdmin);
            Ignore(u => u.IsTransient);
            Ignore(u => u.DomainEvents);
        }
    }
}
