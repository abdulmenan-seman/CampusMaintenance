using FixMyCampus.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FixMyCampus.Infrastructure.Persistence.Configurations;

public class TechnicianCampusConfiguration : IEntityTypeConfiguration<TechnicianCampus>
{
    public void Configure(EntityTypeBuilder<TechnicianCampus> builder)
    {
        builder.HasKey(tc => tc.Id);

        builder.Property(tc => tc.TechnicianProfileId)
               .IsRequired();

        builder.Property(tc => tc.CampusId)
               .IsRequired();

        builder.Property(tc => tc.AuthorizationStatus)
               .IsRequired()
               .HasConversion<int>();

        builder.Property(tc => tc.AuthorizedByUserId)
               .IsRequired();

        builder.Property(tc => tc.AuthorizedAtUtc)
               .IsRequired();

        builder.HasIndex(tc => new { tc.TechnicianProfileId, tc.CampusId });

        builder.HasOne<TechnicianProfile>()
               .WithMany()
               .HasForeignKey(tc => tc.TechnicianProfileId)
               .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne<Campus>()
               .WithMany()
               .HasForeignKey(tc => tc.CampusId)
               .OnDelete(DeleteBehavior.Restrict);

        builder.Property(tc => tc.CreatedAt)
               .IsRequired();
    }
}

