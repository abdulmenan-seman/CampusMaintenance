namespace FixMyCampus.Application.DTOs.Campuses;

public record CampusDetailsDto(
    Guid            Id,
    string          Name,
    string          Code,
    string?         Description,
    string?         Address,
    string          TimeZoneId,
    bool            IsActive,
    DateTimeOffset  CreatedAt,
    DateTimeOffset? UpdatedAt);

