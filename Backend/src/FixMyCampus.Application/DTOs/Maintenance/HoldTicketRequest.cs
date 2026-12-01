namespace FixMyCampus.Application.DTOs.Maintenance;

/// <summary>
/// Request payload to place an in-progress ticket on hold.
/// </summary>
/// <param name="Reason">Mandatory explanation for placing the work on hold (INV-5.2).</param>
public record HoldTicketRequest(string Reason);
