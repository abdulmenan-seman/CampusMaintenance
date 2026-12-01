namespace FixMyCampus.Domain.Enums;

/// <summary>
/// Authorization status for a technician on a specific campus.
/// Used by TechnicianCampus.
/// </summary>
public enum TechnicianAuthorizationStatus
{
    /// <summary>The technician is authorized to work on this campus.</summary>
    Active = 1,

    /// <summary>Authorization has been suspended (temporary).</summary>
    Suspended = 2,

    /// <summary>Authorization has been revoked permanently.</summary>
    Revoked = 3,
}

