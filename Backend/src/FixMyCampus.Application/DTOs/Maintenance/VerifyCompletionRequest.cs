namespace FixMyCampus.Application.DTOs.Maintenance;

/// <summary>
/// Request payload to approve a completion submission, transitioning ticket to Resolved (§4.17).
/// </summary>
/// <param name="Notes">Optional verification notes or sign-off remarks.</param>
public record VerifyCompletionRequest(string? Notes = null);
