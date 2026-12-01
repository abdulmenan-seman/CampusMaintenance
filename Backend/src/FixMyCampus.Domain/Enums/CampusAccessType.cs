namespace FixMyCampus.Domain.Enums;

/// <summary>
/// Represents the operational role granted to a user for a specific campus.
/// Used by UserCampusAccess.
/// </summary>
public enum CampusAccessType
{
    /// <summary>Administers one campus.</summary>
    CampusAdmin = 1,

    /// <summary>Reports and tracks tickets as a staff member.</summary>
    Staff = 2,

    /// <summary>Reports tickets as a student.</summary>
    Student = 3,
}

