using FixMyCampus.Domain.Common;

namespace FixMyCampus.Domain.Entities;

public sealed class Skill : AuditableEntity
{
    public string Name { get; private set; } = string.Empty;

    public string? Description { get; private set; }

    public bool IsActive { get; private set; }

    // Parameterless constructor for EF Core hydration
    private Skill()
    {
    }

    public Skill(string name, string? description = null)
    {
        Name = ValidateAndNormalizeName(name);
        Description = NormalizeOptionalText(description);
        IsActive = true;
    }

    /// <summary>
    /// Atomically updates skill details. Validates all inputs before applying any mutations.
    /// If any input is invalid, the entity state remains completely unchanged.
    /// </summary>
    public void UpdateDetails(string name, string? description)
    {
        // 1. Validate and normalize all values first
        var validName = ValidateAndNormalizeName(name);
        var validDescription = NormalizeOptionalText(description);

        // 2. Commit all values atomically
        Name = validName;
        Description = validDescription;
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
        {
            throw new ArgumentException("Skill name is required.", nameof(name));
        }

        return name.Trim();
    }

    private static string? NormalizeOptionalText(string? value)
    {
        return string.IsNullOrWhiteSpace(value)
            ? null
            : value.Trim();
    }
}

