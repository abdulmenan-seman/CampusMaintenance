namespace FixMyCampus.Application.DTOs.Maintenance;

/// <summary>
/// Request payload to log labor, materials, and work notes on a ticket.
/// </summary>
/// <param name="Description">Mandatory description of work performed and materials used (Spec §4.15).</param>
/// <param name="TimeSpentMinutes">Optional positive duration spent on this task in minutes.</param>
public record CreateWorkLogRequest(string Description, int? TimeSpentMinutes);
