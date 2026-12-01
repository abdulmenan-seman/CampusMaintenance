using FixMyCampus.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FixMyCampus.Infrastructure.Persistence.Configurations;

public class ApplicationUserConfiguration : IEntityTypeConfiguration<ApplicationUser>
{
    public void Configure(EntityTypeBuilder<ApplicationUser> builder)
    {
        builder.Property(u => u.FirstName)
               .IsRequired()
               .HasMaxLength(100);

        builder.Property(u => u.LastName)
               .IsRequired()
               .HasMaxLength(100);

        builder.Property(u => u.UniversityId)
               .IsRequired()
               .HasMaxLength(50);

        builder.HasIndex(u => u.UniversityId)
               .IsUnique();

        builder.Property(u => u.Department)
               .HasMaxLength(150);

        builder.Property(u => u.AccountStatus)
               .HasConversion<string>()    // Store as "Active" / "Suspended" / "Deactivated"
               .IsRequired();

        builder.Property(u => u.CreatedAt)
               .IsRequired();
    }
}

