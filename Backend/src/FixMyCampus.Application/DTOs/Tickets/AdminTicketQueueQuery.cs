using FixMyCampus.Domain.Enums;

namespace FixMyCampus.Application.DTOs.Tickets;

public record AdminTicketQueueQuery(
    int Page = 1,
    int PageSize = 20,
    TicketStatus? Status = null,
    TicketPriority? Priority = null,
    Guid? CampusId = null,
    Guid? BuildingId = null,
    Guid? CategoryId = null,
    DateTimeOffset? FromUtc = null,
    DateTimeOffset? ToUtc = null,
    bool? ReopenRequestsOnly = null,
    bool? SupportRequestsOnly = null);
