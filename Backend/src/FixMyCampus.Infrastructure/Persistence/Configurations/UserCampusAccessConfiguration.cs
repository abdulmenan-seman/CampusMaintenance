using FixMyCampus.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FixMyCampus.Infrastructure.Persistence.Configurations;

public class UserCampusAccessConfiguration : IEntityTypeConfiguration<UserCampusAccess>
{
    public void Configure(EntityTypeBuilder<UserCampusAccess> builder)
    {
        builder.HasKey(u => u.Id);

        builder.Property(u => u.UserId)
               .IsRequired();

        builder.Property(u => u.CampusId)
               .IsRequired();

        // AccessType stored as int
        builder.Property(u => u.AccessType)
               .IsRequired()
               .HasConversion<int>();

        builder.Property(u => u.IsActive)
               .IsRequired();

        builder.Property(u => u.GrantedByUserId)
               .IsRequired();

        builder.Property(u => u.GrantedAtUtc)
               .IsRequired();

        // Index for querying by user — not unique (history is preserved)
        builder.HasIndex(u => new { u.UserId, u.CampusId });

        builder.HasOne<Campus>()
               .WithMany()
               .HasForeignKey(u => u.CampusId)
               .OnDelete(DeleteBehavior.Restrict);

        builder.Property(u => u.CreatedAt)
               .IsRequired();
    }
}

