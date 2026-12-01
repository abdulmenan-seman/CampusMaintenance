namespace FixMyCampus.Application.DTOs.Auth;

/// <summary>
/// The client sends either Email OR UniversityId (not both required).
/// </summary>
public record LoginRequest(
    string? Email,
    string? UniversityId,
    string  Password
);

