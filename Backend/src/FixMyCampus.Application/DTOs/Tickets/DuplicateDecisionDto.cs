using FixMyCampus.Domain.Enums;

namespace FixMyCampus.Application.DTOs.Tickets;

public record DuplicateDecisionDto(
    Guid Id,
    Guid TicketId,
    DuplicateDecision Decision,
    Guid? CanonicalTicketId,
    Guid DecidedByUserId,
    DateTimeOffset DecidedAtUtc,
    string? Reason);
