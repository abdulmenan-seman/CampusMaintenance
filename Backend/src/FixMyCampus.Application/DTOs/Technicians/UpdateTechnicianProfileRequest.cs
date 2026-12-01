namespace FixMyCampus.Application.DTOs.Technicians;

public record UpdateTechnicianProfileRequest(
    string? EmployeeIdentifier,
    string? Description);

