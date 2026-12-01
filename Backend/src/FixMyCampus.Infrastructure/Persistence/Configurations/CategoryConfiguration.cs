using FixMyCampus.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FixMyCampus.Infrastructure.Persistence.Configurations;

public class CategoryConfiguration : IEntityTypeConfiguration<Category>
{
    public void Configure(EntityTypeBuilder<Category> builder)
    {
        builder.HasKey(c => c.Id);

        builder.Property(c => c.Name)
               .IsRequired()
               .HasMaxLength(200);

        builder.HasIndex(c => c.Name)
               .IsUnique();

        builder.Property(c => c.Description)
               .HasMaxLength(2000);

        // DefaultPriority is a nullable enum — store as int
        builder.Property(c => c.DefaultPriority)
               .HasConversion<int?>();

        builder.Property(c => c.IsActive)
               .IsRequired()
               .HasDefaultValue(true);

        builder.Property(c => c.CreatedAt)
               .IsRequired();

        // Configure the private backing field for RequiredSkills
        builder.HasMany(c => c.RequiredSkills)
               .WithOne()
               .HasForeignKey(cs => cs.CategoryId)
               .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(c => c.RequiredSkills)
               .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

