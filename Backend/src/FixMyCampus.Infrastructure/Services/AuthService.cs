using FixMyCampus.Application.DTOs.Auth;
using FixMyCampus.Application.Interfaces.Auth;
using FixMyCampus.Domain.Enums;
using FixMyCampus.Infrastructure.Identity;
using FixMyCampus.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace FixMyCampus.Infrastructure.Services;

public class AuthService(
    UserManager<ApplicationUser>  userManager,
    SignInManager<ApplicationUser> signInManager,
    ApplicationDbContext          dbContext,
    ITokenService                 tokenService,
    IConfiguration                configuration)
    : IAuthService
{
    private readonly int _refreshExpiryDays = int.Parse(
        configuration["JwtSettings:RefreshTokenExpiryDays"] ?? "7");

    // ── Login ──────────────────────────────────────────────────────────────────

    public async Task<AuthResponse> LoginAsync(
        LoginRequest      request,
        string            ipAddress,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.Email) &&
            string.IsNullOrWhiteSpace(request.UniversityId))
        {
            throw new ArgumentException("Provide either an email or a university ID.");
        }

        // Resolve user by email or university ID
        ApplicationUser? user = request.Email is not null
            ? await userManager.FindByEmailAsync(request.Email)
            : await dbContext.Users
                             .FirstOrDefaultAsync(u => u.UniversityId == request.UniversityId, ct);

        if (user is null)
            throw new UnauthorizedAccessException("Invalid credentials.");

        // Account status check
        if (user.AccountStatus != AccountStatus.Active)
            throw new UnauthorizedAccessException(
                $"Account is {user.AccountStatus}. Contact an administrator.");

        // Lockout & password validation using SignInManager (atomic lockout management)
        var signInResult = await signInManager.CheckPasswordSignInAsync(
            user, request.Password, lockoutOnFailure: true);

        if (signInResult.IsLockedOut)
            throw new UnauthorizedAccessException("Account is temporarily locked. Try again later.");

        if (!signInResult.Succeeded)
            throw new UnauthorizedAccessException("Invalid credentials.");

        var response = await BuildTokenPairAsync(user, ipAddress, familyId: Guid.NewGuid().ToString(), ct);
        await dbContext.SaveChangesAsync(ct);
        return response;
    }

    // ── Refresh ────────────────────────────────────────────────────────────────

    public async Task<AuthResponse> RefreshAsync(
        string            rawRefreshToken,
        string            ipAddress,
        CancellationToken ct = default)
    {
        var hash = tokenService.HashToken(rawRefreshToken);
        var now = DateTimeOffset.UtcNow;

        // Atomic conditional update to claim/revoke the active token in a single statement
        int rowsAffected = await dbContext.RefreshTokens
            .Where(t => t.TokenHash == hash && t.RevokedAt == null && t.ExpiresAt > now)
            .ExecuteUpdateAsync(s => s
                .SetProperty(t => t.RevokedAt, now)
                .SetProperty(t => t.RevokedByIp, ipAddress), ct);

        if (rowsAffected == 0)
        {
            // The token is either nonexistent, expired, or already revoked (reuse)
            var existing = await dbContext.RefreshTokens
                .FirstOrDefaultAsync(t => t.TokenHash == hash, ct);

            if (existing is null)
                throw new UnauthorizedAccessException("Invalid refresh token.");

            if (existing.IsExpired)
                throw new UnauthorizedAccessException("Refresh token has expired. Please log in again.");

            // Token was already revoked -> reuse detected! Revoke entire family BEFORE throwing 401
            await RevokeFamilyAsync(existing.FamilyId, ipAddress, "Reuse detected", ct);
            await dbContext.SaveChangesAsync(ct);

            throw new UnauthorizedAccessException(
                "Refresh token reuse detected. All sessions for this login have been revoked.");
        }

        // rowsAffected == 1: we successfully claimed the token!
        var storedToken = await dbContext.RefreshTokens
            .Include(t => t.User)
            .FirstAsync(t => t.TokenHash == hash, ct);

        if (storedToken.User.AccountStatus != AccountStatus.Active)
            throw new UnauthorizedAccessException("Account is not active.");

        // Issue a new pair within the same family (rotation)
        var response = await BuildTokenPairAsync(
            storedToken.User, ipAddress, storedToken.FamilyId, ct);

        // Link the old token to the new one for audit trail
        var newHash = tokenService.HashToken(response.RefreshToken);
        storedToken.ReplacedByTokenHash = newHash;

        await dbContext.SaveChangesAsync(ct);
        return response;
    }

    // ── Revoke (logout) ────────────────────────────────────────────────────────

    public async Task RevokeAsync(
        string            rawRefreshToken,
        string            ipAddress,
        CancellationToken ct = default)
    {
        var hash = tokenService.HashToken(rawRefreshToken);
        var storedToken = await dbContext.RefreshTokens
            .FirstOrDefaultAsync(t => t.TokenHash == hash, ct);

        if (storedToken is null || storedToken.IsRevoked || storedToken.IsExpired)
            return;  // Idempotent

        storedToken.RevokedAt   = DateTimeOffset.UtcNow;
        storedToken.RevokedByIp = ipAddress;
        await dbContext.SaveChangesAsync(ct);
    }

    // ── Change Password ────────────────────────────────────────────────────────

    public async Task<AuthResponse> ChangePasswordAsync(
        string                userId,
        ChangePasswordRequest request,
        string                ipAddress,
        CancellationToken     ct = default)
    {
        if (request.NewPassword != request.ConfirmNewPassword)
            throw new ArgumentException("New password and confirmation do not match.");

        var user = await userManager.FindByIdAsync(userId)
            ?? throw new KeyNotFoundException("User not found.");

        var result = await userManager.ChangePasswordAsync(
            user, request.CurrentPassword, request.NewPassword);

        if (!result.Succeeded)
        {
            var errors = string.Join("; ", result.Errors.Select(e => e.Description));
            throw new InvalidOperationException($"Password change failed: {errors}");
        }

        // Clear MustChangePassword flag if it was set
        if (user.MustChangePassword)
        {
            user.MustChangePassword = false;
            user.UpdatedAt          = DateTimeOffset.UtcNow;
            await userManager.UpdateAsync(user);
        }

        // Revoke prior active refresh tokens
        var activeTokens = await dbContext.RefreshTokens
            .Where(t => t.UserId == userId && t.RevokedAt == null && t.ExpiresAt > DateTimeOffset.UtcNow)
            .ToListAsync(ct);

        foreach (var token in activeTokens)
        {
            token.RevokedAt   = DateTimeOffset.UtcNow;
            token.RevokedByIp = "password-change";
        }

        // Issue fresh token pair for this current session without the MustChangePassword flag
        var newFamilyId = Guid.NewGuid().ToString("N");
        var response = await BuildTokenPairAsync(user, ipAddress, newFamilyId, ct);

        await dbContext.SaveChangesAsync(ct);
        return response;
    }

    // ── Private Helpers ────────────────────────────────────────────────────────

    private async Task<AuthResponse> BuildTokenPairAsync(
        ApplicationUser   user,
        string            ipAddress,
        string            familyId,
        CancellationToken ct)
    {
        var roles = await userManager.GetRolesAsync(user);
        var (accessToken, expiry) = tokenService.GenerateAccessToken(
            user.Id,
            user.Email,
            user.FirstName,
            user.LastName,
            user.UniversityId,
            roles,
            user.MustChangePassword);
            
        var rawRefresh = tokenService.GenerateRefreshToken();
        var hashRefresh = tokenService.HashToken(rawRefresh);

        var refreshToken = new RefreshToken
        {
            TokenHash   = hashRefresh,
            FamilyId    = familyId,
            UserId      = user.Id,
            ExpiresAt   = DateTimeOffset.UtcNow.AddDays(_refreshExpiryDays),
            CreatedByIp = ipAddress
        };

        dbContext.RefreshTokens.Add(refreshToken);
        // Note: SaveChangesAsync is handled atomically by caller

        return new AuthResponse(
            AccessToken:        accessToken,
            RefreshToken:       rawRefresh,
            AccessTokenExpiry:  expiry,
            UserId:             user.Id,
            Email:              user.Email ?? string.Empty,
            Roles:              roles.ToList().AsReadOnly(),
            MustChangePassword: user.MustChangePassword);
    }

    private async Task RevokeFamilyAsync(
        string            familyId,
        string            ipAddress,
        string            reason,
        CancellationToken ct)
    {
        var familyTokens = await dbContext.RefreshTokens
            .Where(t => t.FamilyId == familyId && t.RevokedAt == null)
            .ToListAsync(ct);

        foreach (var t in familyTokens)
        {
            t.RevokedAt   = DateTimeOffset.UtcNow;
            t.RevokedByIp = $"{ipAddress} ({reason})";
        }
    }
}

