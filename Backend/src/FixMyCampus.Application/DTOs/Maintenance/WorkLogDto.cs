namespace FixMyCampus.Application.DTOs.Maintenance;

/// <summary>
/// Data transfer object representing a logged work event.
/// </summary>
public record WorkLogDto(
    Guid Id,
    Guid TicketId,
    Guid TechnicianProfileId,
    string TechnicianName,
    string Description,
    int? TimeSpentMinutes,
    DateTimeOffset CreatedAtUtc);
