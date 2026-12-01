using FixMyCampus.Domain.Common;
using FixMyCampus.Domain.Enums;

namespace FixMyCampus.Domain.Entities;

/// <summary>
/// Represents a reported maintenance ticket.
/// This is the central aggregate root for the maintenance workflow.
/// </summary>
public sealed class Ticket : AuditableEntity
{
    public string TicketNumber { get; private set; } = string.Empty;

    public string Title { get; private set; } = string.Empty;

    public string Description { get; private set; } = string.Empty;

    public Guid ReporterId { get; private set; }

    public Guid CampusId { get; private set; }

    public Guid BuildingId { get; private set; }

    public string? Room { get; private set; }

    public Guid CategoryId { get; private set; }

    public TicketPriority Priority { get; private set; }

    public TicketStatus Status { get; private set; }

    /// <summary>
    /// Set when this ticket is confirmed as a duplicate of another ticket.
    /// </summary>
    public Guid? DuplicateOfTicketId { get; private set; }

    public DateTimeOffset? ResolvedAtUtc { get; private set; }

    // Parameterless constructor for EF Core hydration
    private Ticket()
    {
    }

    public Ticket(
        string ticketNumber,
        string title,
        string description,
        Guid reporterId,
        Guid campusId,
        Guid buildingId,
        string? room,
        Guid categoryId,
        TicketPriority priority)
    {
        // Validate all inputs before mutating any state
        var validTicketNumber = ValidateRequiredText(ticketNumber, "Ticket number is required.", nameof(ticketNumber));
        var validTitle = ValidateRequiredText(title, "Title is required.", nameof(title));
        var validDescription = ValidateRequiredText(description, "Description is required.", nameof(description));

        TicketNumber = validTicketNumber;
        Title = validTitle;
        Description = validDescription;
        ReporterId = ValidateGuid(reporterId, nameof(reporterId), "Reporter ID cannot be empty.");
        CampusId = ValidateGuid(campusId, nameof(campusId), "Campus ID cannot be empty.");
        BuildingId = ValidateGuid(buildingId, nameof(buildingId), "Building ID cannot be empty.");
        Room = NormalizeOptionalText(room);
        CategoryId = ValidateGuid(categoryId, nameof(categoryId), "Category ID cannot be empty.");
        Priority = ValidatePriority(priority);
        Status = TicketStatus.Submitted;
    }

    // ── Status transitions ─────────────────────────────────────────────────

    /// <summary>Transitions Submitted → Approved.</summary>
    public void Approve()
    {
        EnsureStatus(TicketStatus.Submitted, "Ticket must be in Submitted status to approve.");
        Status = TicketStatus.Approved;
    }

    /// <summary>Transitions Submitted → Rejected.</summary>
    public void Reject(string reason)
    {
        if (string.IsNullOrWhiteSpace(reason))
            throw new ArgumentException("Rejection reason is required.", nameof(reason));

        EnsureStatus(TicketStatus.Submitted, "Ticket must be in Submitted status to reject.");
        Status = TicketStatus.Rejected;
    }

    /// <summary>Transitions Approved → Assigned.</summary>
    public void MarkAssigned()
    {
        EnsureStatus(TicketStatus.Approved, "Ticket must be in Approved status to assign.");
        Status = TicketStatus.Assigned;
    }

    /// <summary>
    /// Reassigns this ticket to a new technician (Spec §4.14).
    /// Transitions Assigned, InProgress, or OnHold back to Assigned.
    /// </summary>
    public void Reassign()
    {
        if (Status is not (TicketStatus.Assigned or TicketStatus.InProgress or TicketStatus.OnHold))
        {
            throw new InvalidOperationException(
                $"Cannot reassign ticket in status '{Status}'. Only Assigned, InProgress, or OnHold tickets can be reassigned.");
        }

        Status = TicketStatus.Assigned;
    }

    /// <summary>Transitions Assigned → InProgress.</summary>
    public void MarkInProgress()
    {
        EnsureStatus(TicketStatus.Assigned, "Ticket must be in Assigned status to mark in-progress.");
        Status = TicketStatus.InProgress;
    }

    /// <summary>
    /// Transitions InProgress → OnHold (Spec §5.2).
    /// Pauses maintenance work (e.g. waiting for parts or external contractor).
    /// </summary>
    public void PlaceOnHold(string reason)
    {
        EnsureStatus(TicketStatus.InProgress, "Ticket must be in InProgress status to be placed on hold.");
        if (string.IsNullOrWhiteSpace(reason))
            throw new ArgumentException("A reason is required to place a ticket on hold.", nameof(reason));

        Status = TicketStatus.OnHold;
    }

    /// <summary>
    /// Transitions OnHold → InProgress (Spec §5.2).
    /// Resumes maintenance work once hold condition is resolved.
    /// </summary>
    public void ResumeWork()
    {
        EnsureStatus(TicketStatus.OnHold, "Ticket must be in OnHold status to resume work.");
        Status = TicketStatus.InProgress;
    }

    /// <summary>
    /// Transitions InProgress → Resolved (Spec §5.2, §4.17).
    /// Moves ticket directly to Resolved upon independent verification approval.
    /// </summary>
    public void MarkResolved(DateTimeOffset resolvedAtUtc)
    {
        EnsureStatus(TicketStatus.InProgress, "Ticket must be in InProgress status to resolve.");
        Status = TicketStatus.Resolved;
        ResolvedAtUtc = resolvedAtUtc;
    }

    /// <summary>
    /// Transitions Resolved → Approved (Spec §5.2, §4.18).
    /// Reopens a resolved ticket back into the active workflow.
    /// Note: ResolvedAtUtc is intentionally preserved per §4.18 (resolution history remains).
    /// </summary>
    public void Reopen()
    {
        EnsureStatus(TicketStatus.Resolved, "Only resolved tickets can be reopened.");
        Status = TicketStatus.Approved;
    }

    /// <summary>
    /// Marks this ticket as a confirmed duplicate of another ticket (Spec §4.9).
    /// Does NOT change ticket status — duplicate is a relationship, not a status.
    /// </summary>
    public void MarkAsDuplicate(Guid canonicalTicketId)
    {
        if (canonicalTicketId == Guid.Empty)
            throw new ArgumentException("Canonical ticket ID cannot be empty.", nameof(canonicalTicketId));

        if (canonicalTicketId == Id)
            throw new ArgumentException("A ticket cannot be a duplicate of itself.", nameof(canonicalTicketId));

        DuplicateOfTicketId = canonicalTicketId;
    }

    // ── Reporter editing ───────────────────────────────────────────────────

    /// <summary>
    /// Updates the editable fields of a Submitted ticket.
    /// Only allowed while the ticket is in Submitted status.
    /// Validates all inputs atomically before applying changes.
    /// </summary>
    public void UpdateByReporter(
        string title,
        string description,
        Guid campusId,
        Guid buildingId,
        string? room,
        Guid categoryId)
    {
        EnsureStatus(TicketStatus.Submitted, "Ticket can only be edited while in Submitted status.");

        // Validate all first
        var validTitle = ValidateRequiredText(title, "Title is required.", nameof(title));
        var validDescription = ValidateRequiredText(description, "Description is required.", nameof(description));
        var validCampusId = ValidateGuid(campusId, nameof(campusId), "Campus ID cannot be empty.");
        var validBuildingId = ValidateGuid(buildingId, nameof(buildingId), "Building ID cannot be empty.");
        var validCategoryId = ValidateGuid(categoryId, nameof(categoryId), "Category ID cannot be empty.");
        var validRoom = NormalizeOptionalText(room);

        // Commit atomically
        Title = validTitle;
        Description = validDescription;
        CampusId = validCampusId;
        BuildingId = validBuildingId;
        Room = validRoom;
        CategoryId = validCategoryId;
    }

    // ── Administrative operations ──────────────────────────────────────────

    /// <summary>Changes the ticket's priority. Authorized administrators only.</summary>
    public void ChangePriority(TicketPriority newPriority)
    {
        Priority = ValidatePriority(newPriority);
    }

    // ── Helpers ───────────────────────────────────────────────────────────

    private void EnsureStatus(TicketStatus required, string message)
    {
        if (Status != required)
            throw new InvalidOperationException(message);
    }

    private static string ValidateRequiredText(string value, string message, string paramName)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException(message, paramName);

        return value.Trim();
    }

    private static string? NormalizeOptionalText(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static Guid ValidateGuid(Guid value, string paramName, string message)
    {
        if (value == Guid.Empty)
            throw new ArgumentException(message, paramName);

        return value;
    }

    private static TicketPriority ValidatePriority(TicketPriority priority)
    {
        if (!Enum.IsDefined(priority))
            throw new ArgumentException("Invalid ticket priority.", nameof(priority));

        return priority;
    }
}

