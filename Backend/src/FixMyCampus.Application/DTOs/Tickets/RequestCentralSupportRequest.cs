namespace FixMyCampus.Application.DTOs.Tickets;

/// <summary>
/// Request payload submitted by a Campus Administrator to request Central Administrator support
/// for specialized personnel, skills, or mutual aid (§2.5).
/// </summary>
public record RequestCentralSupportRequest(
    string Reason);
