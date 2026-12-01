using FixMyCampus.Domain.Common;
using FixMyCampus.Domain.Enums;

namespace FixMyCampus.Domain.Entities;

/// <summary>
/// Records an administrator's decision on a duplicate ticket suggestion.
/// </summary>
public sealed class TicketDuplicateDecision : BaseEntity
{
    public Guid TicketId { get; private set; }

    /// <summary>Null when the decision is Dismissed.</summary>
    public Guid? CanonicalTicketId { get; private set; }

    public DuplicateDecision Decision { get; private set; }

    public string? Reason { get; private set; }

    public Guid DecidedByUserId { get; private set; }

    public DateTimeOffset DecidedAtUtc { get; private set; }

    // Parameterless constructor for EF Core hydration
    private TicketDuplicateDecision()
    {
    }

    public TicketDuplicateDecision(
        Guid ticketId,
        DuplicateDecision decision,
        Guid decidedByUserId,
        DateTimeOffset decidedAtUtc,
        Guid? canonicalTicketId = null,
        string? reason = null)
    {
        if (ticketId == Guid.Empty)
            throw new ArgumentException("Ticket ID cannot be empty.", nameof(ticketId));

        if (decidedByUserId == Guid.Empty)
            throw new ArgumentException("DecidedBy user ID cannot be empty.", nameof(decidedByUserId));

        if (!Enum.IsDefined(decision))
            throw new ArgumentException("Invalid duplicate decision.", nameof(decision));

        if (decision == DuplicateDecision.Confirmed)
        {
            if (canonicalTicketId is null || canonicalTicketId == Guid.Empty)
                throw new ArgumentException("Canonical ticket ID is required when decision is Confirmed.", nameof(canonicalTicketId));

            if (canonicalTicketId == ticketId)
                throw new ArgumentException("A ticket cannot be a duplicate of itself.", nameof(canonicalTicketId));
        }

        TicketId = ticketId;
        Decision = decision;
        CanonicalTicketId = canonicalTicketId;
        DecidedByUserId = decidedByUserId;
        DecidedAtUtc = decidedAtUtc;
        Reason = NormalizeOptionalText(reason);
    }

    private static string? NormalizeOptionalText(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}

