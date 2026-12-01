namespace FixMyCampus.Domain.Enums;

/// <summary>
/// Status of a technician's assignment to a ticket.
/// </summary>
public enum AssignmentStatus
{
    /// <summary>Assignment is active and the technician is responsible.</summary>
    Active = 1,

    /// <summary>Technician has accepted the assignment.</summary>
    Accepted = 2,

    /// <summary>Assignment ended because the technician was reassigned or removed.</summary>
    Ended = 3,

    /// <summary>Technician completed the work and submitted for verification.</summary>
    CompletionSubmitted = 4,
}

