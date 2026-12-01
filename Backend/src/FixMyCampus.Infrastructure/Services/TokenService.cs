using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using FixMyCampus.Application.Interfaces.Auth;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace FixMyCampus.Infrastructure.Services;

public class TokenService(IConfiguration configuration) : ITokenService
{
    private readonly string _secret   = configuration["JwtSettings:Secret"]
                                        ?? throw new InvalidOperationException("JwtSettings:Secret is not configured.");
    private readonly string _issuer   = configuration["JwtSettings:Issuer"]   ?? "FixMyCampusApi";
    private readonly string _audience = configuration["JwtSettings:Audience"] ?? "FixMyCampusClient";
    private readonly int    _expiryMinutes = int.Parse(
        configuration["JwtSettings:AccessTokenExpiryMinutes"] ?? "15");

    public (string Token, DateTimeOffset Expiry) GenerateAccessToken(
        string userId,
        string? email,
        string firstName,
        string lastName,
        string universityId,
        IList<string> roles,
        bool mustChangePassword = false)
    {
        var expiry  = DateTimeOffset.UtcNow.AddMinutes(_expiryMinutes);
        var key     = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_secret));
        var creds   = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub,        userId),
            new(ClaimTypes.NameIdentifier,          userId),
            new(JwtRegisteredClaimNames.Email,      email ?? string.Empty),
            new(JwtRegisteredClaimNames.GivenName,  firstName),
            new(JwtRegisteredClaimNames.FamilyName, lastName),
            new(JwtRegisteredClaimNames.Jti,        Guid.NewGuid().ToString()),
            new("university_id",                    universityId)
        };

        if (mustChangePassword)
        {
            claims.Add(new Claim("must_change_pwd", "true"));
        }

        // Add one claim per role so standard ClaimsPrincipal role checks work
        foreach (var role in roles)
        {
            claims.Add(new Claim(ClaimTypes.Role, role));
        }

        var token = new JwtSecurityToken(
            issuer:             _issuer,
            audience:           _audience,
            claims:             claims,
            notBefore:          DateTimeOffset.UtcNow.UtcDateTime,
            expires:            expiry.UtcDateTime,
            signingCredentials: creds);

        return (new JwtSecurityTokenHandler().WriteToken(token), expiry);
    }

    public string GenerateRefreshToken()
    {
        // 32 cryptographically random bytes, Base64Url encoded
        var bytes = RandomNumberGenerator.GetBytes(32);
        return Base64UrlEncoder.Encode(bytes);
    }

    public string HashToken(string rawToken)
    {
        var bytes     = Encoding.UTF8.GetBytes(rawToken);
        var hashBytes = SHA256.HashData(bytes);
        return Convert.ToBase64String(hashBytes);
    }
}

