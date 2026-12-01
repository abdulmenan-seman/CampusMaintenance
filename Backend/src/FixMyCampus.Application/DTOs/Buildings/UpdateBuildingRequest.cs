namespace FixMyCampus.Application.DTOs.Buildings;

public record UpdateBuildingRequest(
    string  Name,
    string  Code,
    string? Description,
    string? Location,
    double? Latitude,
    double? Longitude);

