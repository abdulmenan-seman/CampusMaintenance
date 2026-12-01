namespace FixMyCampus.Application.DTOs.Campuses;

public record UpdateCampusRequest(
    string  Name,
    string  Code,
    string? Description,
    string? Address,
    string  TimeZoneId);

