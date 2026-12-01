namespace FixMyCampus.Application.DTOs.Maintenance;

/// <summary>
/// Request payload to reject completion and return ticket assignment for rework (§4.17, §13.9).
/// </summary>
/// <param name="RejectionReason">Mandatory explanation detailing defects or required rework.</param>
public record ReturnForReworkRequest(string RejectionReason);
