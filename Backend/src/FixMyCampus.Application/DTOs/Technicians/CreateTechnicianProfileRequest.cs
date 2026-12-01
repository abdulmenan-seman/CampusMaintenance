namespace FixMyCampus.Application.DTOs.Technicians;

public record CreateTechnicianProfileRequest(
    Guid    UserId,
    string? EmployeeIdentifier,
    string? Description);

