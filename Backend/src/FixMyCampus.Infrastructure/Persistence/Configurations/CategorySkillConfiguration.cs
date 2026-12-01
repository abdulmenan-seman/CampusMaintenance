using FixMyCampus.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FixMyCampus.Infrastructure.Persistence.Configurations;

public class CategorySkillConfiguration : IEntityTypeConfiguration<CategorySkill>
{
    public void Configure(EntityTypeBuilder<CategorySkill> builder)
    {
        // Composite PK — no surrogate GUID
        builder.HasKey(cs => new { cs.CategoryId, cs.SkillId });

        // FK to Category configured in CategoryConfiguration (cascade delete)
        // FK to Skill — restrict: removing a skill should not cascade through category associations
        builder.HasOne<Skill>()
               .WithMany()
               .HasForeignKey(cs => cs.SkillId)
               .OnDelete(DeleteBehavior.Restrict);
    }
}

