namespace FixMyCampus.Application.DTOs.Buildings;

public record BuildingDetailsDto(
    Guid            Id,
    Guid            CampusId,
    string          Name,
    string          Code,
    string?         Description,
    string?         Location,
    double?         Latitude,
    double?         Longitude,
    bool            IsActive,
    DateTimeOffset  CreatedAt,
    DateTimeOffset? UpdatedAt);

