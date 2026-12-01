namespace FixMyCampus.Application.Interfaces.Auth;

public interface ITokenService
{
    /// <summary>
    /// Generates a signed JWT access token for the given user claims.
    /// Returns the token string and its UTC expiry time.
    /// </summary>
    (string Token, DateTimeOffset Expiry) GenerateAccessToken(
        string userId,
        string? email,
        string firstName,
        string lastName,
        string universityId,
        IList<string> roles,
        bool mustChangePassword = false);

    /// <summary>
    /// Generates a cryptographically random refresh token (Base64Url encoded).
    /// </summary>
    string GenerateRefreshToken();

    /// <summary>
    /// Hashes a raw refresh token with SHA-256, returning the Base64 encoded hash.
    /// </summary>
    string HashToken(string rawToken);
}

