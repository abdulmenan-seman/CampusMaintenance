using FixMyCampus.Domain.Common;
using FixMyCampus.Domain.Enums;

namespace FixMyCampus.Domain.Entities;

/// <summary>
/// Represents a user's campus-specific access grant.
/// A user may hold one active access grant per campus.
/// </summary>
public sealed class UserCampusAccess : AuditableEntity
{
    public Guid UserId { get; private set; }

    public Guid CampusId { get; private set; }

    public CampusAccessType AccessType { get; private set; }

    public bool IsActive { get; private set; }

    public Guid GrantedByUserId { get; private set; }

    public DateTimeOffset GrantedAtUtc { get; private set; }

    public DateTimeOffset? RevokedAtUtc { get; private set; }

    // Parameterless constructor for EF Core hydration
    private UserCampusAccess()
    {
    }

    public UserCampusAccess(
        Guid userId,
        Guid campusId,
        CampusAccessType accessType,
        Guid grantedByUserId,
        DateTimeOffset grantedAtUtc)
    {
        UserId = ValidateGuid(userId, nameof(userId), "User ID cannot be empty.");
        CampusId = ValidateGuid(campusId, nameof(campusId), "Campus ID cannot be empty.");
        AccessType = ValidateAccessType(accessType);
        GrantedByUserId = ValidateGuid(grantedByUserId, nameof(grantedByUserId), "GrantedBy user ID cannot be empty.");
        GrantedAtUtc = grantedAtUtc;
        IsActive = true;
    }

    /// <summary>
    /// Revokes this campus access grant. No-op if already revoked.
    /// </summary>
    public void Revoke(DateTimeOffset revokedAtUtc)
    {
        if (!IsActive)
            return;

        IsActive = false;
        RevokedAtUtc = revokedAtUtc;
    }

    /// <summary>
    /// Reactivates a previously revoked access grant.
    /// </summary>
    public void Reactivate()
    {
        IsActive = true;
        RevokedAtUtc = null;
    }

    private static Guid ValidateGuid(Guid value, string paramName, string message)
    {
        if (value == Guid.Empty)
            throw new ArgumentException(message, paramName);

        return value;
    }

    private static CampusAccessType ValidateAccessType(CampusAccessType accessType)
    {
        if (!Enum.IsDefined(accessType))
            throw new ArgumentException("Invalid campus access type.", nameof(accessType));

        return accessType;
    }
}

