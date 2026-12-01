namespace FixMyCampus.Domain.Entities;

/// <summary>
/// Represents the association between a Category and a required Skill.
/// Category owns this relationship; Skill remains an independent entity.
/// </summary>
public sealed class CategorySkill
{
    public Guid CategoryId { get; private set; }

    public Guid SkillId { get; private set; }

    // Parameterless constructor for EF Core hydration
    private CategorySkill()
    {
    }

    internal CategorySkill(Guid categoryId, Guid skillId)
    {
        if (categoryId == Guid.Empty)
            throw new ArgumentException("Category ID cannot be empty.", nameof(categoryId));

        if (skillId == Guid.Empty)
            throw new ArgumentException("Skill ID cannot be empty.", nameof(skillId));

        CategoryId = categoryId;
        SkillId = skillId;
    }
}

