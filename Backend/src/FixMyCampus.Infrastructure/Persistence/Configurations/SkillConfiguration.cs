using FixMyCampus.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FixMyCampus.Infrastructure.Persistence.Configurations;

public class SkillConfiguration : IEntityTypeConfiguration<Skill>
{
    public void Configure(EntityTypeBuilder<Skill> builder)
    {
        builder.HasKey(s => s.Id);

        builder.Property(s => s.Name)
               .IsRequired()
               .HasMaxLength(200);

        builder.HasIndex(s => s.Name)
               .IsUnique();

        builder.Property(s => s.Description)
               .HasMaxLength(2000);

        builder.Property(s => s.IsActive)
               .IsRequired()
               .HasDefaultValue(true);

        builder.Property(s => s.CreatedAt)
               .IsRequired();
    }
}

