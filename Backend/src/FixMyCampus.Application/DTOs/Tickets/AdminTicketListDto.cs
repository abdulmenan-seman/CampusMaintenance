using FixMyCampus.Domain.Enums;

namespace FixMyCampus.Application.DTOs.Tickets;

public record AdminTicketListDto(
    Guid Id,
    string TicketNumber,
    string Title,
    TicketPriority Priority,
    TicketStatus Status,
    Guid CampusId,
    string CampusName,
    Guid BuildingId,
    string BuildingName,
    string? Room,
    Guid CategoryId,
    string CategoryName,
    Guid ReporterId,
    Guid? DuplicateOfTicketId,
    DateTimeOffset CreatedAtUtc,
    bool HasPendingReopenRequest = false,
    string? ReopenReason = null,
    bool HasPendingSupportRequest = false,
    string? SupportRequestReason = null);
