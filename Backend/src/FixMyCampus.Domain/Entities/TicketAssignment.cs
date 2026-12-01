using FixMyCampus.Domain.Common;
using FixMyCampus.Domain.Enums;

namespace FixMyCampus.Domain.Entities;

/// <summary>
/// Records a technician assignment to a ticket.
/// Previous assignments are retained when a reassignment occurs.
/// </summary>
public sealed class TicketAssignment : BaseEntity
{
    public Guid TicketId { get; private set; }

    public Guid TechnicianProfileId { get; private set; }

    public Guid AssignedByUserId { get; private set; }

    public AssignmentStatus AssignmentStatus { get; private set; }

    public DateTimeOffset AssignedAtUtc { get; private set; }

    public DateTimeOffset? EndedAtUtc { get; private set; }

    public string? AssignmentReason { get; private set; }

    // Parameterless constructor for EF Core hydration
    private TicketAssignment()
    {
    }

    public TicketAssignment(
        Guid ticketId,
        Guid technicianProfileId,
        Guid assignedByUserId,
        DateTimeOffset assignedAtUtc,
        string? assignmentReason = null)
    {
        if (ticketId == Guid.Empty)
            throw new ArgumentException("Ticket ID cannot be empty.", nameof(ticketId));

        if (technicianProfileId == Guid.Empty)
            throw new ArgumentException("TechnicianProfile ID cannot be empty.", nameof(technicianProfileId));

        if (assignedByUserId == Guid.Empty)
            throw new ArgumentException("AssignedBy user ID cannot be empty.", nameof(assignedByUserId));

        TicketId = ticketId;
        TechnicianProfileId = technicianProfileId;
        AssignedByUserId = assignedByUserId;
        AssignedAtUtc = assignedAtUtc;
        AssignmentStatus = AssignmentStatus.Active;
        AssignmentReason = NormalizeOptionalText(assignmentReason);
    }

    /// <summary>Transitions Active → Accepted.</summary>
    public void Accept()
    {
        if (AssignmentStatus != AssignmentStatus.Active)
            throw new InvalidOperationException(
                "Assignment must be Active to accept.");

        AssignmentStatus = AssignmentStatus.Accepted;
    }

    /// <summary>
    /// Transitions Active or Accepted → Ended.
    /// Used when a technician is reassigned or removed.
    /// </summary>
    public void End(DateTimeOffset endedAtUtc)
    {
        if (AssignmentStatus is AssignmentStatus.Ended or AssignmentStatus.CompletionSubmitted)
            throw new InvalidOperationException(
                "Assignment cannot be ended from its current status.");

        AssignmentStatus = AssignmentStatus.Ended;
        EndedAtUtc = endedAtUtc;
    }

    /// <summary>Transitions Accepted → CompletionSubmitted.</summary>
    public void MarkCompletionSubmitted()
    {
        if (AssignmentStatus != AssignmentStatus.Accepted)
            throw new InvalidOperationException(
                "Assignment must be Accepted to submit completion.");

        AssignmentStatus = AssignmentStatus.CompletionSubmitted;
    }

    /// <summary>
    /// Transitions CompletionSubmitted → Ended.
    /// Used when work is verified and resolved (Spec §4.16).
    /// </summary>
    public void Complete(DateTimeOffset completedAtUtc)
    {
        if (AssignmentStatus != AssignmentStatus.CompletionSubmitted)
            throw new InvalidOperationException(
                "Assignment must be CompletionSubmitted to complete.");

        AssignmentStatus = AssignmentStatus.Ended;
        EndedAtUtc = completedAtUtc;
    }

    /// <summary>
    /// Transitions CompletionSubmitted → Accepted.
    /// Used when verification is rejected and the ticket is returned for rework (§4.17).
    /// </summary>
    public void ReturnForRework()
    {
        if (AssignmentStatus != AssignmentStatus.CompletionSubmitted)
            throw new InvalidOperationException(
                "Assignment must be CompletionSubmitted to return for rework.");

        AssignmentStatus = AssignmentStatus.Accepted;
    }

    private static string? NormalizeOptionalText(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}

