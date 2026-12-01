namespace FixMyCampus.Domain.Entities;

/// <summary>
/// Connects a TechnicianProfile to a Skill.
/// Owned by TechnicianProfile.
/// </summary>
public sealed class TechnicianSkill
{
    public Guid TechnicianProfileId { get; private set; }

    public Guid SkillId { get; private set; }

    // Parameterless constructor for EF Core hydration
    private TechnicianSkill()
    {
    }

    internal TechnicianSkill(Guid technicianProfileId, Guid skillId)
    {
        if (technicianProfileId == Guid.Empty)
            throw new ArgumentException("TechnicianProfile ID cannot be empty.", nameof(technicianProfileId));

        if (skillId == Guid.Empty)
            throw new ArgumentException("Skill ID cannot be empty.", nameof(skillId));

        TechnicianProfileId = technicianProfileId;
        SkillId = skillId;
    }
}

