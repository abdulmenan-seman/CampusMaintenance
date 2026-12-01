using FixMyCampus.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FixMyCampus.Infrastructure.Persistence.Configurations;

public class SlaPolicyConfiguration : IEntityTypeConfiguration<SlaPolicy>
{
    public void Configure(EntityTypeBuilder<SlaPolicy> builder)
    {
        builder.HasKey(sp => sp.Id);

        builder.Property(sp => sp.Name)
               .IsRequired()
               .HasMaxLength(100);

        builder.Property(sp => sp.Priority)
               .IsRequired()
               .HasConversion<int>();

        builder.Property(sp => sp.CategoryId);

        builder.Property(sp => sp.CampusId);

        builder.Property(sp => sp.ResponseTargetHours)
               .IsRequired();

        builder.Property(sp => sp.ResolutionTargetHours)
               .IsRequired();

        builder.Property(sp => sp.WarningThresholdPercentage)
               .IsRequired()
               .HasDefaultValue(75);

        builder.Property(sp => sp.IsActive)
               .IsRequired()
               .HasDefaultValue(true);

        builder.Property(sp => sp.CreatedAt)
               .IsRequired();

        // Specificity lookup index (Spec §7.2, §11.4)
        builder.HasIndex(sp => new { sp.Priority, sp.CategoryId, sp.CampusId, sp.IsActive });

        builder.HasOne<Category>()
               .WithMany()
               .HasForeignKey(sp => sp.CategoryId)
               .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne<Campus>()
               .WithMany()
               .HasForeignKey(sp => sp.CampusId)
               .OnDelete(DeleteBehavior.SetNull);
    }
}
