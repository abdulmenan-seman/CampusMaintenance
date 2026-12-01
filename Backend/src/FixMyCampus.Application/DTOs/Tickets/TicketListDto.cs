using FixMyCampus.Domain.Enums;

namespace FixMyCampus.Application.DTOs.Tickets;

public record TicketListDto(
    Guid           Id,
    string         TicketNumber,
    string         Title,
    TicketPriority Priority,
    TicketStatus   Status,
    Guid           CampusId,
    DateTimeOffset CreatedAt,
    string?        CampusName = null,
    string?        CampusCode = null,
    bool           HasPendingSupportRequest = false,
    string?        SupportRequestReason = null);

