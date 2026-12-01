using FixMyCampus.Domain.Common;
using FixMyCampus.Domain.Enums;

namespace FixMyCampus.Domain.Entities;

/// <summary>
/// Represents a campus authorization grant for a technician.
/// Owned by TechnicianProfile.
/// </summary>
public sealed class TechnicianCampus : AuditableEntity
{
    public Guid TechnicianProfileId { get; private set; }

    public Guid CampusId { get; private set; }

    public TechnicianAuthorizationStatus AuthorizationStatus { get; private set; }

    public Guid AuthorizedByUserId { get; private set; }

    public DateTimeOffset AuthorizedAtUtc { get; private set; }

    public DateTimeOffset? RevokedAtUtc { get; private set; }

    // Parameterless constructor for EF Core hydration
    private TechnicianCampus()
    {
    }

    public TechnicianCampus(
        Guid technicianProfileId,
        Guid campusId,
        Guid authorizedByUserId,
        DateTimeOffset authorizedAtUtc)
    {
        if (technicianProfileId == Guid.Empty)
            throw new ArgumentException("TechnicianProfile ID cannot be empty.", nameof(technicianProfileId));

        if (campusId == Guid.Empty)
            throw new ArgumentException("Campus ID cannot be empty.", nameof(campusId));

        if (authorizedByUserId == Guid.Empty)
            throw new ArgumentException("AuthorizedBy user ID cannot be empty.", nameof(authorizedByUserId));

        TechnicianProfileId = technicianProfileId;
        CampusId = campusId;
        AuthorizedByUserId = authorizedByUserId;
        AuthorizedAtUtc = authorizedAtUtc;
        AuthorizationStatus = TechnicianAuthorizationStatus.Active;
    }

    public void Suspend() => AuthorizationStatus = TechnicianAuthorizationStatus.Suspended;

    public void Revoke(DateTimeOffset revokedAtUtc)
    {
        AuthorizationStatus = TechnicianAuthorizationStatus.Revoked;
        RevokedAtUtc = revokedAtUtc;
    }

    public void Reactivate() => AuthorizationStatus = TechnicianAuthorizationStatus.Active;
}

