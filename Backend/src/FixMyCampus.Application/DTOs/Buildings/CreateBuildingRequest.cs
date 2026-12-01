namespace FixMyCampus.Application.DTOs.Buildings;

public record CreateBuildingRequest(
    Guid    CampusId,
    string  Name,
    string  Code,
    string? Description,
    string? Location,
    double? Latitude,
    double? Longitude);

