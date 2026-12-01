namespace FixMyCampus.Application.DTOs.Technicians;

public record AuthorizeTechnicianCampusRequest(Guid CampusId, string? Reason);

