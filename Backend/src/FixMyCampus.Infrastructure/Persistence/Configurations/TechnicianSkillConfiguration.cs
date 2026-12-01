using FixMyCampus.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FixMyCampus.Infrastructure.Persistence.Configurations;

public class TechnicianSkillConfiguration : IEntityTypeConfiguration<TechnicianSkill>
{
    public void Configure(EntityTypeBuilder<TechnicianSkill> builder)
    {
        // Composite PK — no surrogate GUID
        builder.HasKey(ts => new { ts.TechnicianProfileId, ts.SkillId });

        // FK to TechnicianProfile configured in TechnicianProfileConfiguration (cascade delete)
        // FK to Skill — restrict
        builder.HasOne<Skill>()
               .WithMany()
               .HasForeignKey(ts => ts.SkillId)
               .OnDelete(DeleteBehavior.Restrict);
    }
}

