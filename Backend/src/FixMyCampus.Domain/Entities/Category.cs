using FixMyCampus.Domain.Common;
using FixMyCampus.Domain.Enums;

namespace FixMyCampus.Domain.Entities;

public sealed class Category : AuditableEntity
{
    private readonly List<CategorySkill> _requiredSkills = [];

    public string Name { get; private set; } = string.Empty;

    public string? Description { get; private set; }

    /// <summary>
    /// Optional default priority assigned to tickets in this category.
    /// </summary>
    public TicketPriority? DefaultPriority { get; private set; }

    public bool IsActive { get; private set; }

    public IReadOnlyCollection<CategorySkill> RequiredSkills => _requiredSkills.AsReadOnly();

    // Parameterless constructor for EF Core hydration
    private Category()
    {
    }

    public Category(
        string name,
        string? description = null,
        TicketPriority? defaultPriority = null)
    {
        Name = ValidateAndNormalizeName(name);
        Description = NormalizeOptionalText(description);
        DefaultPriority = ValidatePriority(defaultPriority);
        IsActive = true;
    }

    /// <summary>
    /// Atomically updates category details. Validates all inputs before applying any mutations.
    /// If any input is invalid, the entity state remains completely unchanged.
    /// </summary>
    public void UpdateDetails(
        string name,
        string? description,
        TicketPriority? defaultPriority)
    {
        // 1. Validate and normalize all values first
        var validName = ValidateAndNormalizeName(name);
        var validDescription = NormalizeOptionalText(description);
        var validPriority = ValidatePriority(defaultPriority);

        // 2. Commit all values atomically
        Name = validName;
        Description = validDescription;
        DefaultPriority = validPriority;
    }

    /// <summary>
    /// Adds a required-skill association to this category.
    /// Idempotent: a duplicate SkillId is silently ignored.
    /// </summary>
    /// <param name="skillId">ID of the required skill. Must not be Guid.Empty.</param>
    public void AddRequiredSkill(Guid skillId)
    {
        if (skillId == Guid.Empty)
            throw new ArgumentException("Skill ID cannot be empty.", nameof(skillId));

        // Idempotent: skip if already present
        if (_requiredSkills.Any(cs => cs.SkillId == skillId))
            return;

        _requiredSkills.Add(new CategorySkill(Id, skillId));
    }

    /// <summary>
    /// Removes the required-skill association for the given skill ID.
    /// Does NOT delete the referenced Skill entity.
    /// No-op if the association does not exist.
    /// </summary>
    public void RemoveRequiredSkill(Guid skillId)
    {
        var association = _requiredSkills.FirstOrDefault(cs => cs.SkillId == skillId);

        if (association is not null)
            _requiredSkills.Remove(association);
    }

    public void Activate()
    {
        IsActive = true;
    }

    public void Deactivate()
    {
        IsActive = false;
    }

    private static string ValidateAndNormalizeName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Category name is required.", nameof(name));

        return name.Trim();
    }

    private static string? NormalizeOptionalText(string? value)
    {
        return string.IsNullOrWhiteSpace(value)
            ? null
            : value.Trim();
    }

    private static TicketPriority? ValidatePriority(TicketPriority? priority)
    {
        if (priority.HasValue && !Enum.IsDefined(priority.Value))
            throw new ArgumentException("Invalid ticket priority value.", nameof(priority));

        return priority;
    }
}

