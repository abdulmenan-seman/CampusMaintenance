namespace FixMyCampus.Application.DTOs.Campuses;

public record CampusListDto(
    Guid   Id,
    string Name,
    string Code,
    bool   IsActive);

