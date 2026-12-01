namespace FixMyCampus.Application.DTOs.Tickets;

public record ReassignTechnicianRequest(
    Guid   NewTechnicianProfileId,
    string ReassignmentReason);
