namespace FixMyCampus.Application.DTOs.Tickets;

/// <summary>
/// Payload submitted by an administrator when declining/rejecting a reporter's reopen request.
/// </summary>
/// <param name="Reason">Mandatory explanation why the reopen request is being rejected.</param>
public record RejectReopenRequest(string Reason);
