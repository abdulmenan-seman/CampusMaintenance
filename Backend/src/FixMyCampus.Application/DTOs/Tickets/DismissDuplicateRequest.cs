namespace FixMyCampus.Application.DTOs.Tickets;

public record DismissDuplicateRequest(
    Guid CandidateTicketId,
    string? Reason = null);
