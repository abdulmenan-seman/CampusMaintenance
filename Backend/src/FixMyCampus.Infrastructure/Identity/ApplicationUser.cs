using FixMyCampus.Domain.Enums;
using Microsoft.AspNetCore.Identity;

namespace FixMyCampus.Infrastructure.Identity;

public class ApplicationUser : IdentityUser
{
    public required string FirstName    { get; set; }
    public required string LastName     { get; set; }

    /// <summary>
    /// The campus-issued student or staff ID (e.g. "STU-2024-0042").
    /// Used as an alternative login credential.
    /// </summary>
    public required string UniversityId { get; set; }

    public string? Department           { get; set; }
    public AccountStatus AccountStatus  { get; set; } = AccountStatus.Active;
    public bool MustChangePassword      { get; set; } = false;
    public DateTimeOffset CreatedAt     { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? UpdatedAt    { get; set; }

    // Navigation
    public ICollection<RefreshToken> RefreshTokens { get; set; } = [];
}

