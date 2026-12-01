using FixMyCampus.Domain.Enums;

namespace FixMyCampus.Application.DTOs.Tickets;

public record PossibleDuplicateDto(
    Guid TicketId,
    string TicketNumber,
    string Title,
    string Description,
    TicketStatus Status,
    TicketPriority Priority,
    Guid CampusId,
    string CampusName,
    Guid BuildingId,
    string BuildingName,
    string? Room,
    Guid CategoryId,
    string CategoryName,
    DateTimeOffset CreatedAtUtc,
    string MatchReason);
