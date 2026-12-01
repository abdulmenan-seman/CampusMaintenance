namespace FixMyCampus.Application.DTOs.Technicians;

public record TechnicianListDto(
    Guid Id,
    Guid UserId,
    string? EmployeeIdentifier,
    bool IsActive,
    string? FullName = null,
    string? Email = null,
    IReadOnlyList<Guid>? SkillIds = null,
    IReadOnlyList<Guid>? AuthorizedCampusIds = null,
    int ActiveTicketCount = 0);

