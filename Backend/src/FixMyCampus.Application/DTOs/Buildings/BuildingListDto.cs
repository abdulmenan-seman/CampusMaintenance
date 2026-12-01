namespace FixMyCampus.Application.DTOs.Buildings;

public record BuildingListDto(
    Guid   Id,
    Guid   CampusId,
    string Name,
    string Code,
    bool   IsActive);

