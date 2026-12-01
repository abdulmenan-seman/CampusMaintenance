using FixMyCampus.Domain.Enums;

namespace FixMyCampus.Application.DTOs.Tickets;

public record TicketDetailsDto(
    Guid             Id,
    string           TicketNumber,
    string           Title,
    string           Description,
    Guid             ReporterId,
    Guid             CampusId,
    Guid             BuildingId,
    string?          Room,
    Guid             CategoryId,
    TicketPriority   Priority,
    TicketStatus     Status,
    Guid?            DuplicateOfTicketId,
    DateTimeOffset?  ResolvedAtUtc,
    DateTimeOffset   CreatedAt,
    DateTimeOffset?  UpdatedAt,
    string?          CampusName = null,
    string?          CampusCode = null,
    string?          BuildingName = null,
    string?          BuildingCode = null,
    string?          CategoryName = null,
    bool             HasPendingReopenRequest = false,
    string?          ReopenReason = null,
    bool             HasPendingSupportRequest = false,
    string?          SupportRequestReason = null);

