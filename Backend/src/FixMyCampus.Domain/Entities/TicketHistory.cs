using FixMyCampus.Domain.Common;

namespace FixMyCampus.Domain.Entities;

/// <summary>
/// Append-only record of an event in a ticket's lifecycle.
/// Created by application-layer handlers; never mutated after insertion.
/// </summary>
public sealed class TicketHistory : BaseEntity
{
    public Guid TicketId { get; private set; }

    public Guid ActorUserId { get; private set; }

    public string EventType { get; private set; } = string.Empty;

    public string? OldValue { get; private set; }

    public string? NewValue { get; private set; }

    public string? Description { get; private set; }

    public DateTimeOffset CreatedAtUtc { get; private set; }

    // Parameterless constructor for EF Core hydration
    private TicketHistory()
    {
    }

    public TicketHistory(
        Guid ticketId,
        Guid actorUserId,
        string eventType,
        string? oldValue,
        string? newValue,
        string? description,
        DateTimeOffset createdAtUtc)
    {
        if (ticketId == Guid.Empty)
            throw new ArgumentException("Ticket ID cannot be empty.", nameof(ticketId));

        if (actorUserId == Guid.Empty)
            throw new ArgumentException("Actor user ID cannot be empty.", nameof(actorUserId));

        if (string.IsNullOrWhiteSpace(eventType))
            throw new ArgumentException("Event type is required.", nameof(eventType));

        TicketId = ticketId;
        ActorUserId = actorUserId;
        EventType = eventType.Trim();
        OldValue = NormalizeOptionalText(oldValue);
        NewValue = NormalizeOptionalText(newValue);
        Description = NormalizeOptionalText(description);
        CreatedAtUtc = createdAtUtc;
    }

    private static string? NormalizeOptionalText(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}

