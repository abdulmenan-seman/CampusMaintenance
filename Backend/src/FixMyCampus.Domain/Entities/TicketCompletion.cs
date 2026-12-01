using FixMyCampus.Domain.Common;
using FixMyCampus.Domain.Enums;

namespace FixMyCampus.Domain.Entities;

/// <summary>
/// Records a technician's completion attempt for a ticket.
/// Each repair attempt creates a new record.
/// </summary>
public sealed class TicketCompletion : BaseEntity
{
    public Guid TicketId { get; private set; }

    public Guid TechnicianProfileId { get; private set; }

    public string? CompletionNotes { get; private set; }

    public DateTimeOffset SubmittedAtUtc { get; private set; }

    public CompletionVerificationStatus VerificationStatus { get; private set; }

    public Guid? VerifiedByUserId { get; private set; }

    public DateTimeOffset? VerifiedAtUtc { get; private set; }

    public string? VerificationNotes { get; private set; }

    // Parameterless constructor for EF Core hydration
    private TicketCompletion()
    {
    }

    public TicketCompletion(
        Guid ticketId,
        Guid technicianProfileId,
        DateTimeOffset submittedAtUtc,
        string? completionNotes = null)
    {
        if (ticketId == Guid.Empty)
            throw new ArgumentException("Ticket ID cannot be empty.", nameof(ticketId));

        if (technicianProfileId == Guid.Empty)
            throw new ArgumentException("TechnicianProfile ID cannot be empty.", nameof(technicianProfileId));

        TicketId = ticketId;
        TechnicianProfileId = technicianProfileId;
        SubmittedAtUtc = submittedAtUtc;
        CompletionNotes = NormalizeOptionalText(completionNotes);
        VerificationStatus = CompletionVerificationStatus.Pending;
    }

    /// <summary>Transitions Pending → Verified. Throws if not Pending.</summary>
    public void Verify(Guid verifiedByUserId, DateTimeOffset verifiedAtUtc, string? notes = null)
    {
        if (VerificationStatus != CompletionVerificationStatus.Pending)
            throw new InvalidOperationException(
                "Completion can only be verified when Pending.");

        if (verifiedByUserId == Guid.Empty)
            throw new ArgumentException("VerifiedBy user ID cannot be empty.", nameof(verifiedByUserId));

        VerificationStatus = CompletionVerificationStatus.Verified;
        VerifiedByUserId = verifiedByUserId;
        VerifiedAtUtc = verifiedAtUtc;
        VerificationNotes = NormalizeOptionalText(notes);
    }

    /// <summary>Transitions Pending → Rejected. Throws if not Pending.</summary>
    public void Reject(Guid rejectedByUserId, DateTimeOffset rejectedAtUtc, string? notes = null)
    {
        if (VerificationStatus != CompletionVerificationStatus.Pending)
            throw new InvalidOperationException(
                "Completion can only be rejected when Pending.");

        if (rejectedByUserId == Guid.Empty)
            throw new ArgumentException("RejectedBy user ID cannot be empty.", nameof(rejectedByUserId));

        VerificationStatus = CompletionVerificationStatus.Rejected;
        VerifiedByUserId = rejectedByUserId;
        VerifiedAtUtc = rejectedAtUtc;
        VerificationNotes = NormalizeOptionalText(notes);
    }

    private static string? NormalizeOptionalText(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}

