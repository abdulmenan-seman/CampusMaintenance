namespace FixMyCampus.Domain.Enums;

/// <summary>
/// Lifecycle status of a maintenance ticket (Spec §5.1).
/// Exactly 7 statuses. Duplicate and completion submission are NOT ticket statuses.
/// </summary>
public enum TicketStatus
{
    /// <summary>1 — Report has been submitted and awaits review.</summary>
    Submitted = 1,

    /// <summary>2 — Report is accepted and awaits assignment.</summary>
    Approved = 2,

    /// <summary>3 — A technician has been assigned.</summary>
    Assigned = 3,

    /// <summary>4 — Maintenance work is underway.</summary>
    InProgress = 4,

    /// <summary>5 — Work is temporarily paused.</summary>
    OnHold = 5,

    /// <summary>6 — Work has been independently verified.</summary>
    Resolved = 6,

    /// <summary>7 — Report has been rejected.</summary>
    Rejected = 7,
}
