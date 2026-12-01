using FixMyCampus.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FixMyCampus.Infrastructure.Persistence.Configurations;

public class TechnicianProfileConfiguration : IEntityTypeConfiguration<TechnicianProfile>
{
    public void Configure(EntityTypeBuilder<TechnicianProfile> builder)
    {
        builder.HasKey(t => t.Id);

        builder.Property(t => t.UserId)
               .IsRequired();

        // One user → at most one technician profile
        builder.HasIndex(t => t.UserId)
               .IsUnique();

        builder.Property(t => t.EmployeeIdentifier)
               .HasMaxLength(100);

        builder.Property(t => t.Description)
               .HasMaxLength(2000);

        builder.Property(t => t.IsActive)
               .IsRequired();

        builder.Property(t => t.CreatedAt)
               .IsRequired();

        // Configure the private backing field for Skills
        builder.HasMany(t => t.Skills)
               .WithOne()
               .HasForeignKey(ts => ts.TechnicianProfileId)
               .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(t => t.Skills)
               .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

