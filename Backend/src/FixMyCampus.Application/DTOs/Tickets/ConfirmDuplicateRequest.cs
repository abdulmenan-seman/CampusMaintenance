namespace FixMyCampus.Application.DTOs.Tickets;

public record ConfirmDuplicateRequest(
    Guid CanonicalTicketId,
    string? Reason = null);
