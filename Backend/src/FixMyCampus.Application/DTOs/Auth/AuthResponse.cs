namespace FixMyCampus.Application.DTOs.Auth;

public record AuthResponse(
    string AccessToken,
    string RefreshToken,
    DateTimeOffset AccessTokenExpiry,
    string UserId,
    string Email,
    IReadOnlyList<string> Roles,
    bool MustChangePassword = false
);

