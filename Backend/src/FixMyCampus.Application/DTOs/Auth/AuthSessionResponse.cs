namespace FixMyCampus.Application.DTOs.Auth;

public record AuthSessionResponse(
    string UserId,
    string Email,
    IReadOnlyList<string> Roles,
    DateTimeOffset? AccessTokenExpiry,
    bool MustChangePassword = false
);
