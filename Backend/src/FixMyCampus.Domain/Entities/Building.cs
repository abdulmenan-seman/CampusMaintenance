using FixMyCampus.Domain.Common;
using FixMyCampus.Domain.ValueObjects;

namespace FixMyCampus.Domain.Entities;

public sealed class Building : AuditableEntity
{
    public Guid CampusId { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public string Code { get; private set; } = string.Empty;

    public string? Description { get; private set; }

    public string? Location { get; private set; }

    public GeoLocation? Coordinates { get; private set; }

    public bool IsActive { get; private set; }

    // Parameterless constructor for EF Core hydration
    private Building()
    {
    }

    public Building(
        Guid campusId,
        string name,
        string code,
        string? description = null,
        string? location = null,
        GeoLocation? coordinates = null)
    {
        CampusId = ValidateCampusId(campusId);
        Name = ValidateAndNormalizeName(name);
        Code = ValidateAndNormalizeCode(code);
        Description = NormalizeOptionalText(description);
        Location = NormalizeOptionalText(location);
        Coordinates = coordinates;
        IsActive = true;
    }

    /// <summary>
    /// Atomically updates building details. Validates all inputs before applying any mutations.
    /// If any input is invalid, the entity state remains completely unchanged.
    /// </summary>
    public void UpdateDetails(
        string name,
        string code,
        string? description,
        string? location,
        GeoLocation? coordinates)
    {
        // 1. Validate and normalize all values first
        var validName = ValidateAndNormalizeName(name);
        var validCode = ValidateAndNormalizeCode(code);
        var validDescription = NormalizeOptionalText(description);
        var validLocation = NormalizeOptionalText(location);

        // 2. Commit all values atomically
        Name = validName;
        Code = validCode;
        Description = validDescription;
        Location = validLocation;
        Coordinates = coordinates;
    }

    public void Activate()
    {
        IsActive = true;
    }

    public void Deactivate()
    {
        IsActive = false;
    }

    private static Guid ValidateCampusId(Guid campusId)
    {
        if (campusId == Guid.Empty)
        {
            throw new ArgumentException("Campus ID cannot be empty.", nameof(campusId));
        }

        return campusId;
    }

    private static string ValidateAndNormalizeName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Building name is required.", nameof(name));
        }

        return name.Trim();
    }

    private static string ValidateAndNormalizeCode(string code)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            throw new ArgumentException("Building code is required.", nameof(code));
        }

        return code.Trim().ToUpperInvariant();
    }

    private static string? NormalizeOptionalText(string? value)
    {
        return string.IsNullOrWhiteSpace(value)
            ? null
            : value.Trim();
    }
}

