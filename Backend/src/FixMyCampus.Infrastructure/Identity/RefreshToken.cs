namespace FixMyCampus.Infrastructure.Identity;

public class RefreshToken
{
    public int             Id                   { get; set; }
    public required string TokenHash            { get; set; }  // SHA-256 of the raw token
    public required string FamilyId             { get; set; }  // Groups all rotations of one session
    public required string UserId               { get; set; }
    public DateTimeOffset  CreatedAt            { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset  ExpiresAt            { get; set; }
    public DateTimeOffset? RevokedAt            { get; set; }
    public string?         ReplacedByTokenHash  { get; set; }  // Points to successor token
    public required string CreatedByIp          { get; set; }
    public string?         RevokedByIp          { get; set; }

    // Computed helpers (not mapped to columns)
    public bool IsExpired  => DateTimeOffset.UtcNow >= ExpiresAt;
    public bool IsRevoked  => RevokedAt.HasValue;
    public bool IsActive   => !IsRevoked && !IsExpired;

    // Navigation
    public ApplicationUser User { get; set; } = null!;
}

