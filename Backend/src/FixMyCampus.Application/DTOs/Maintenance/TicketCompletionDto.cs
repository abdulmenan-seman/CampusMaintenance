using FixMyCampus.Domain.Enums;

namespace FixMyCampus.Application.DTOs.Maintenance;

/// <summary>
/// Data transfer object representing a completion submission attempt and its verification lifecycle.
/// </summary>
public record TicketCompletionDto(
    Guid Id,
    Guid TicketId,
    Guid TechnicianProfileId,
    string TechnicianName,
    string? CompletionNotes,
    DateTimeOffset SubmittedAtUtc,
    CompletionVerificationStatus VerificationStatus,
    Guid? VerifiedByUserId,
    string? VerifiedByName,
    DateTimeOffset? VerifiedAtUtc,
    string? VerificationNotes,
    List<Guid> EvidenceAttachmentIds);
