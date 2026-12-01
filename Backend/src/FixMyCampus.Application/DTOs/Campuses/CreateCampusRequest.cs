namespace FixMyCampus.Application.DTOs.Campuses;

public record CreateCampusRequest(
    string  Name,
    string  Code,
    string? Description,
    string? Address,
    string  TimeZoneId);

