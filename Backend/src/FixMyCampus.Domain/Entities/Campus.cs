using FixMyCampus.Domain.Common;

namespace FixMyCampus.Domain.Entities;

public sealed class Campus : AuditableEntity
{
    public string Name { get; private set; } = string.Empty;

    public string Code { get; private set; } = string.Empty;

    public string? Description { get; private set; }

    public string? Address { get; private set; }

    public string TimeZoneId { get; private set; } = string.Empty;

    public bool IsActive { get; private set; }

    // Parameterless constructor for EF Core hydration
    private Campus()
    {
    }

    public Campus(
        string name,
        string code,
        string timeZoneId,
        string? description = null,
        string? address = null)
    {
        Name = ValidateAndNormalizeName(name);
        Code = ValidateAndNormalizeCode(code);
        TimeZoneId = ValidateAndNormalizeTimeZoneId(timeZoneId);
        Description = NormalizeOptionalText(description);
        Address = NormalizeOptionalText(address);
        IsActive = true;
    }

    /// <summary>
    /// Atomically updates campus details. Validates all inputs before applying any mutations.
    /// If any input is invalid, the entity state remains completely unchanged.
    /// </summary>
    public void UpdateDetails(
        string name,
        string code,
        string timeZoneId,
        string? description,
        string? address)
    {
        // 1. Validate and normalize all values first
        var validName = ValidateAndNormalizeName(name);
        var validCode = ValidateAndNormalizeCode(code);
        var validTimeZoneId = ValidateAndNormalizeTimeZoneId(timeZoneId);
        var validDescription = NormalizeOptionalText(description);
        var validAddress = NormalizeOptionalText(address);

        // 2. Commit all values atomically
        Name = validName;
        Code = validCode;
        TimeZoneId = validTimeZoneId;
        Description = validDescription;
        Address = validAddress;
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
            throw new ArgumentException("Campus name is required.", nameof(name));
        }

        return name.Trim();
    }

    private static string ValidateAndNormalizeCode(string code)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            throw new ArgumentException("Campus code is required.", nameof(code));
        }

        return code.Trim().ToUpperInvariant();
    }

    private static string ValidateAndNormalizeTimeZoneId(string timeZoneId)
    {
        if (string.IsNullOrWhiteSpace(timeZoneId))
        {
            throw new ArgumentException("Campus time zone is required.", nameof(timeZoneId));
        }

        return timeZoneId.Trim();
    }

    private static string? NormalizeOptionalText(string? value)
    {
        return string.IsNullOrWhiteSpace(value)
            ? null
            : value.Trim();
    }
}

