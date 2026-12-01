using FixMyCampus.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FixMyCampus.Infrastructure.Persistence.Configurations;

public class BuildingConfiguration : IEntityTypeConfiguration<Building>
{
    public void Configure(EntityTypeBuilder<Building> builder)
    {
        builder.HasKey(b => b.Id);

        builder.Property(b => b.Name)
               .IsRequired()
               .HasMaxLength(200);

        builder.Property(b => b.Code)
               .IsRequired()
               .HasMaxLength(20);

        builder.Property(b => b.Description)
               .HasMaxLength(2000);

        builder.Property(b => b.Location)
               .HasMaxLength(500);

        // Map GeoLocation value object as owned entity (two nullable columns)
        builder.OwnsOne(b => b.Coordinates, geo =>
        {
            geo.Property(g => g.Latitude)
               .HasColumnName("Latitude");

            geo.Property(g => g.Longitude)
               .HasColumnName("Longitude");
        });

        builder.Property(b => b.IsActive)
               .IsRequired()
               .HasDefaultValue(true);

        builder.Property(b => b.CreatedAt)
               .IsRequired();

        builder.HasOne<Campus>()
               .WithMany()
               .HasForeignKey(b => b.CampusId)
               .OnDelete(DeleteBehavior.Restrict);

        // Building code is unique within a campus
        builder.HasIndex(b => new { b.CampusId, b.Code })
               .IsUnique();
    }
}

