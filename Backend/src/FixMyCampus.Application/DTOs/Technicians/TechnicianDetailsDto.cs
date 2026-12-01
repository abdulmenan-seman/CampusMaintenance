namespace FixMyCampus.Application.DTOs.Technicians;

public record TechnicianDetailsDto(
    Guid                        Id,
    Guid                        UserId,
    string?                     EmployeeIdentifier,
    string?                     Description,
    bool                        IsActive,
    IReadOnlyList<Guid>         SkillIds,
    IReadOnlyList<TechnicianCampusDto> CampusAuthorizations,
    DateTimeOffset              CreatedAt,
    DateTimeOffset?             UpdatedAt);

