namespace FixMyCampus.Domain.Constants;

public static class AppRoles
{
    // ── Tier 1: Platform ───────────────────────────────────────────────────────
    /// <summary>Full platform control. Created only by the deployment seeder.</summary>
    public const string SystemAdmin   = "SystemAdmin";

    // ── Tier 2: Administration ─────────────────────────────────────────────────
    /// <summary>Manages all campuses. Assigned only by SystemAdmin.</summary>
    public const string CentralAdmin  = "CentralAdmin";

    /// <summary>Manages a single campus. Assigned by SystemAdmin or CentralAdmin.</summary>
    public const string CampusAdmin   = "CampusAdmin";

    // ── Tier 3: Operational ────────────────────────────────────────────────────
    /// <summary>Assigned to and resolves issues.</summary>
    public const string Technician    = "Technician";

    // ── Tier 4: End Users ──────────────────────────────────────────────────────
    /// <summary>Raises and views own issues.</summary>
    public const string Staff         = "Staff";

    /// <summary>Raises and views own issues.</summary>
    public const string Student       = "Student";

    // ── Helpers ────────────────────────────────────────────────────────────────
    /// <summary>All roles that can be assigned via the API (excludes SystemAdmin).</summary>
    public static readonly IReadOnlyList<string> Assignable =
    [
        CentralAdmin, CampusAdmin, Technician, Staff, Student
    ];

    /// <summary>Roles that require SystemAdmin privilege to assign.</summary>
    public static readonly IReadOnlyList<string> RequireSystemAdminToAssign =
    [
        CentralAdmin
    ];
}

