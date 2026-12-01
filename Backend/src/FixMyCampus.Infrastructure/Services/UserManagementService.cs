using System.Security.Cryptography;
using FixMyCampus.Application.DTOs.Auth;
using FixMyCampus.Application.DTOs.Notifications;
using FixMyCampus.Application.Interfaces.Auth;
using FixMyCampus.Application.Interfaces.Notifications;
using FixMyCampus.Domain.Constants;
using FixMyCampus.Domain.Entities;
using FixMyCampus.Domain.Enums;
using FixMyCampus.Infrastructure.Identity;
using FixMyCampus.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace FixMyCampus.Infrastructure.Services;

public class UserManagementService(
    UserManager<ApplicationUser> userManager,
    ApplicationDbContext         dbContext,
    IOutboxService?              outboxService = null)
    : IUserManagementService
{
    // ── Create User ────────────────────────────────────────────────────────────

    public async Task<UserInfoDto> CreateUserAsync(
        CreateUserRequest request,
        string            requestingUserId,
        CancellationToken ct = default)
    {
        // Business rule: SystemAdmin role cannot be assigned via API at all
        if (request.Role == AppRoles.SystemAdmin)
            throw new InvalidOperationException("Cannot assign the SystemAdmin role via the API.");

        // Business rule: only a SystemAdmin can create a CentralAdmin account
        if (request.Role == AppRoles.CentralAdmin)
        {
            var requester = await userManager.FindByIdAsync(requestingUserId)
                ?? throw new KeyNotFoundException("Requesting user not found.");

            if (!await userManager.IsInRoleAsync(requester, AppRoles.SystemAdmin))
                throw new UnauthorizedAccessException(
                    "Only a SystemAdmin can create CentralAdmin accounts.");
        }

        // Business rule: only SystemAdmin or CentralAdmin can create a CampusAdmin account
        if (request.Role == AppRoles.CampusAdmin)
        {
            var requester = await userManager.FindByIdAsync(requestingUserId)
                ?? throw new KeyNotFoundException("Requesting user not found.");

            bool isSystemAdmin  = await userManager.IsInRoleAsync(requester, AppRoles.SystemAdmin);
            bool isCentralAdmin = await userManager.IsInRoleAsync(requester, AppRoles.CentralAdmin);

            if (!isSystemAdmin && !isCentralAdmin)
                throw new UnauthorizedAccessException(
                    "Only a SystemAdmin or CentralAdmin can create CampusAdmin accounts.");
        }

        // Validate role is in the assignable set
        if (!AppRoles.Assignable.Contains(request.Role))
            throw new ArgumentException($"Invalid role '{request.Role}'.");

        var user = new ApplicationUser
        {
            UserName           = request.Email,
            Email              = request.Email,
            FirstName          = request.FirstName,
            LastName           = request.LastName,
            UniversityId       = request.UniversityId,
            Department         = request.Department,
            AccountStatus      = AccountStatus.Active,
            MustChangePassword = true,
            EmailConfirmed     = true   // Bypass email confirmation for admin-created accounts
        };

        var temporaryPassword = string.IsNullOrWhiteSpace(request.Password)
            ? GenerateTemporaryPassword()
            : request.Password;

        var createResult = await userManager.CreateAsync(user, temporaryPassword);
        if (!createResult.Succeeded)
        {
            var errors = string.Join("; ", createResult.Errors.Select(e => e.Description));
            throw new InvalidOperationException($"User creation failed: {errors}");
        }

        var roleResult = await userManager.AddToRoleAsync(user, request.Role);
        if (!roleResult.Succeeded)
        {
            // Roll back: remove the user
            await userManager.DeleteAsync(user);
            var errors = string.Join("; ", roleResult.Errors.Select(e => e.Description));
            throw new InvalidOperationException($"Role assignment failed: {errors}");
        }

        // Provision TechnicianProfile (§2.3) so technician is active for dispatch & recommendations
        if (request.Role == AppRoles.Technician)
        {
            await EnsureTechnicianProfileAsync(user, ct);
        }

        // Enqueue welcome notification with login credentials
        if (outboxService is not null)
        {
            var payload = new UserWelcomeNotificationPayload(
                UserId: Guid.TryParse(user.Id, out var parsedGuid) ? parsedGuid : Guid.Empty,
                Email: user.Email ?? string.Empty,
                FirstName: user.FirstName,
                LastName: user.LastName,
                UniversityId: user.UniversityId ?? string.Empty,
                Role: request.Role,
                TemporaryPassword: temporaryPassword,
                LoginUrl: "/login");

            await outboxService.EnqueueEventAsync("UserWelcomeNotification", payload, ct);
        }

        return await BuildUserInfoDtoAsync(user);
    }

    private static string GenerateTemporaryPassword()
    {
        const string uppers = "ABCDEFGHJKLMNPQRSTUVWXYZ";
        const string lowers = "abcdefghijkmnopqrstuvwxyz";
        const string digits = "23456789";
        const string specials = "!@#$%^&*?";

        var chars = new char[12];
        chars[0] = uppers[RandomNumberGenerator.GetInt32(uppers.Length)];
        chars[1] = uppers[RandomNumberGenerator.GetInt32(uppers.Length)];
        chars[2] = lowers[RandomNumberGenerator.GetInt32(lowers.Length)];
        chars[3] = lowers[RandomNumberGenerator.GetInt32(lowers.Length)];
        chars[4] = digits[RandomNumberGenerator.GetInt32(digits.Length)];
        chars[5] = digits[RandomNumberGenerator.GetInt32(digits.Length)];
        chars[6] = specials[RandomNumberGenerator.GetInt32(specials.Length)];
        chars[7] = specials[RandomNumberGenerator.GetInt32(specials.Length)];

        const string all = uppers + lowers + digits + specials;
        for (int i = 8; i < 12; i++)
        {
            chars[i] = all[RandomNumberGenerator.GetInt32(all.Length)];
        }

        RandomNumberGenerator.Shuffle(chars.AsSpan());
        return new string(chars);
    }

    // ── Get User By Id ─────────────────────────────────────────────────────────

    public async Task<UserInfoDto> GetUserByIdAsync(
        string            userId,
        CancellationToken ct = default)
    {
        var user = await userManager.FindByIdAsync(userId)
            ?? throw new KeyNotFoundException($"User '{userId}' not found.");

        return await BuildUserInfoDtoAsync(user);
    }

    // ── Get Users (Paginated) ──────────────────────────────────────────────────

    public async Task<(IReadOnlyList<UserInfoDto> Items, int TotalCount)> GetUsersAsync(
        int               page,
        int               pageSize,
        CancellationToken ct = default)
    {
        page     = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query      = dbContext.Users.AsNoTracking().OrderBy(u => u.LastName).ThenBy(u => u.FirstName);
        var totalCount = await query.CountAsync(ct);

        var users = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        var dtos = new List<UserInfoDto>(users.Count);
        foreach (var user in users)
            dtos.Add(await BuildUserInfoDtoAsync(user));

        return (dtos.AsReadOnly(), totalCount);
    }

    // ── Update Account Status ──────────────────────────────────────────────────

    public async Task UpdateStatusAsync(
        string            userId,
        AccountStatus     newStatus,
        CancellationToken ct = default)
    {
        var user = await userManager.FindByIdAsync(userId)
            ?? throw new KeyNotFoundException($"User '{userId}' not found.");

        if (await userManager.IsInRoleAsync(user, AppRoles.SystemAdmin))
            throw new InvalidOperationException("Cannot change the status of a SystemAdmin account.");

        user.AccountStatus = newStatus;
        user.UpdatedAt     = DateTimeOffset.UtcNow;

        var result = await userManager.UpdateAsync(user);
        if (!result.Succeeded)
        {
            var errors = string.Join("; ", result.Errors.Select(e => e.Description));
            throw new InvalidOperationException($"Status update failed: {errors}");
        }
    }

    // ── Assign Role ────────────────────────────────────────────────────────────

    public async Task AssignRoleAsync(
        string            userId,
        string            role,
        string            requestingUserId,
        CancellationToken ct = default)
    {
        if (role == AppRoles.SystemAdmin)
            throw new InvalidOperationException("Cannot assign the SystemAdmin role via the API.");

        // Only SystemAdmin can assign CentralAdmin
        if (role == AppRoles.CentralAdmin)
        {
            var requester = await userManager.FindByIdAsync(requestingUserId)
                ?? throw new KeyNotFoundException("Requesting user not found.");

            if (!await userManager.IsInRoleAsync(requester, AppRoles.SystemAdmin))
                throw new UnauthorizedAccessException(
                    "Only a SystemAdmin can assign the CentralAdmin role.");
        }

        // Only SystemAdmin or CentralAdmin can assign CampusAdmin
        if (role == AppRoles.CampusAdmin)
        {
            var requester = await userManager.FindByIdAsync(requestingUserId)
                ?? throw new KeyNotFoundException("Requesting user not found.");

            bool isSystemAdmin  = await userManager.IsInRoleAsync(requester, AppRoles.SystemAdmin);
            bool isCentralAdmin = await userManager.IsInRoleAsync(requester, AppRoles.CentralAdmin);

            if (!isSystemAdmin && !isCentralAdmin)
                throw new UnauthorizedAccessException(
                    "Only a SystemAdmin or CentralAdmin can assign the CampusAdmin role.");
        }

        if (!AppRoles.Assignable.Contains(role))
            throw new ArgumentException($"Invalid role '{role}'.");

        var user = await userManager.FindByIdAsync(userId)
            ?? throw new KeyNotFoundException($"User '{userId}' not found.");

        if (await userManager.IsInRoleAsync(user, role))
            return;  // Idempotent

        var result = await userManager.AddToRoleAsync(user, role);
        if (!result.Succeeded)
        {
            var errors = string.Join("; ", result.Errors.Select(e => e.Description));
            throw new InvalidOperationException($"Role assignment failed: {errors}");
        }

        // Provision TechnicianProfile (§2.3) so technician is active for dispatch & recommendations
        if (role == AppRoles.Technician)
        {
            await EnsureTechnicianProfileAsync(user, ct);
        }
    }

    private async Task EnsureTechnicianProfileAsync(ApplicationUser user, CancellationToken ct)
    {
        if (Guid.TryParse(user.Id, out var userGuid))
        {
            var exists = await dbContext.TechnicianProfiles.AnyAsync(tp => tp.UserId == userGuid, ct);
            if (!exists)
            {
                var profile = new TechnicianProfile(
                    userGuid,
                    user.UniversityId,
                    $"{user.FirstName} {user.LastName} - Maintenance Technician");
                dbContext.TechnicianProfiles.Add(profile);
                await dbContext.SaveChangesAsync(ct);
            }
        }
    }

    // ── Remove Role ────────────────────────────────────────────────────────────

    public async Task RemoveRoleAsync(
        string            userId,
        string            role,
        CancellationToken ct = default)
    {
        if (role == AppRoles.SystemAdmin)
            throw new InvalidOperationException("Cannot remove the SystemAdmin role via the API.");

        var user = await userManager.FindByIdAsync(userId)
            ?? throw new KeyNotFoundException($"User '{userId}' not found.");

        if (!await userManager.IsInRoleAsync(user, role))
            return;  // Idempotent

        var result = await userManager.RemoveFromRoleAsync(user, role);
        if (!result.Succeeded)
        {
            var errors = string.Join("; ", result.Errors.Select(e => e.Description));
            throw new InvalidOperationException($"Role removal failed: {errors}");
        }
    }

    // ── Private Helpers ────────────────────────────────────────────────────────

    private async Task<UserInfoDto> BuildUserInfoDtoAsync(ApplicationUser user)
    {
        var roles = await userManager.GetRolesAsync(user);
        return new UserInfoDto(
            Id:            user.Id,
            FirstName:     user.FirstName,
            LastName:      user.LastName,
            Email:         user.Email ?? string.Empty,
            UniversityId:  user.UniversityId,
            Department:    user.Department,
            AccountStatus: user.AccountStatus,
            CreatedAt:     user.CreatedAt,
            Roles:         roles.ToList().AsReadOnly());
    }
}

