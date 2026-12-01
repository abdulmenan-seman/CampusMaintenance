using FixMyCampus.Domain.Enums;

namespace FixMyCampus.Application.DTOs.Tickets;

public record TicketAssignmentDto(
    Guid             Id,
    Guid             TicketId,
    Guid             TechnicianProfileId,
    string           TechnicianName,
    string           TechnicianEmail,
    Guid             AssignedByUserId,
    string           AssignedByName,
    AssignmentStatus Status,
    DateTimeOffset   AssignedAtUtc,
    DateTimeOffset?  EndedAtUtc,
    string?          AssignmentReason);
