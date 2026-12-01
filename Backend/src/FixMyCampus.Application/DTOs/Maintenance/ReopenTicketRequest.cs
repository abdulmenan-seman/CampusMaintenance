namespace FixMyCampus.Application.DTOs.Maintenance;

/// <summary>
/// Optional request payload when an administrator reopens a resolved ticket (§4.18).
/// </summary>
/// <param name="Reason">Optional explanation why the ticket is being reopened.</param>
public record ReopenTicketRequest(string? Reason = null);
