using FixMyCampus.Domain.Enums;

namespace FixMyCampus.Application.DTOs.Maintenance;

/// <summary>
/// Summary projection of an active ticket assignment for the technician dashboard (§13.7).
/// </summary>
public record TechnicianAssignmentSummaryDto(
    Guid AssignmentId,
    Guid TicketId,
    string TicketNumber,
    string Title,
    TicketPriority Priority,
    TicketStatus TicketStatus,
    AssignmentStatus AssignmentStatus,
    string CampusName,
    string BuildingName,
    string Room,
    DateTimeOffset AssignedAtUtc);
