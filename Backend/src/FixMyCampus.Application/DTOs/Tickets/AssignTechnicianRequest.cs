namespace FixMyCampus.Application.DTOs.Tickets;

public record AssignTechnicianRequest(
    Guid    TechnicianProfileId,
    string? AssignmentReason);
