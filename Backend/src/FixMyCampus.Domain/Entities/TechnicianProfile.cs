using FixMyCampus.Domain.Common;

namespace FixMyCampus.Domain.Entities;

/// <summary>
/// Represents the professional maintenance profile linked to an Identity user.
/// A technician profile links an existing user account; it does NOT create
/// new credentials. One user may have at most one TechnicianProfile.
/// </summary>
public sealed class TechnicianProfile : AuditableEntity
{
    private readonly List<TechnicianSkill> _skills = [];

    public Guid UserId { get; private set; }

    /// <summary>Optional employee or staff identifier (e.g. badge number).</summary>
    public string? EmployeeIdentifier { get; private set; }

    public string? Description { get; private set; }

    public bool IsActive { get; private set; }

    /// <summary>
    /// Skills assigned to this technician.
    /// Campus authorizations are managed through separate TechnicianCampus entities
    /// (queried by TechnicianProfileId) to keep the aggregate boundary minimal.
    /// </summary>
    public IReadOnlyCollection<TechnicianSkill> Skills => _skills.AsReadOnly();

    // Parameterless constructor for EF Core hydration
    private TechnicianProfile()
    {
    }

    public TechnicianProfile(
        Guid userId,
        string? employeeIdentifier = null,
        string? description = null)
    {
        if (userId == Guid.Empty)
            throw new ArgumentException("User ID cannot be empty.", nameof(userId));

        UserId = userId;
        EmployeeIdentifier = NormalizeOptionalText(employeeIdentifier);
        Description = NormalizeOptionalText(description);
        IsActive = true;
    }

    /// <summary>
    /// Atomically updates the profile's editable details.
    /// </summary>
    public void UpdateDetails(string? employeeIdentifier, string? description)
    {
        EmployeeIdentifier = NormalizeOptionalText(employeeIdentifier);
        Description = NormalizeOptionalText(description);
    }

    public void Activate() => IsActive = true;

    public void Deactivate() => IsActive = false;

    /// <summary>
    /// Adds a skill to this technician profile. Idempotent — duplicate SkillId is ignored.
    /// </summary>
    public void AddSkill(Guid skillId)
    {
        if (skillId == Guid.Empty)
            throw new ArgumentException("Skill ID cannot be empty.", nameof(skillId));

        if (_skills.Any(s => s.SkillId == skillId))
            return;

        _skills.Add(new TechnicianSkill(Id, skillId));
    }

    /// <summary>
    /// Removes a skill from this technician profile. No-op if not present.
    /// Does NOT delete the referenced Skill entity.
    /// </summary>
    public void RemoveSkill(Guid skillId)
    {
        var association = _skills.FirstOrDefault(s => s.SkillId == skillId);
        if (association is not null)
            _skills.Remove(association);
    }

    private static string? NormalizeOptionalText(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
