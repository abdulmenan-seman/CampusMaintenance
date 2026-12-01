namespace FixMyCampus.Application.DTOs.Tickets;

public record TicketHistoryDto(
    Guid           Id,
    Guid           TicketId,
    Guid           ActorUserId,
    string         EventType,
    string?        OldValue,
    string?        NewValue,
    string?        Description,
    DateTimeOffset CreatedAtUtc);

