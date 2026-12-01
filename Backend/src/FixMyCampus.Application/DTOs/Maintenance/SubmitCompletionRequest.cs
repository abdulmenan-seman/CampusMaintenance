namespace FixMyCampus.Application.DTOs.Maintenance;

/// <summary>
/// Request payload to submit repair completion for administrative verification.
/// Submitting does NOT resolve the ticket (§4.16).
/// </summary>
/// <param name="CompletionNotes">Optional summary notes of repair actions performed.</param>
/// <param name="AttachmentIds">Optional list of attachment IDs representing completion evidence (§4.16, §22.5).</param>
public record SubmitCompletionRequest(
    string? CompletionNotes,
    List<Guid>? AttachmentIds = null);
