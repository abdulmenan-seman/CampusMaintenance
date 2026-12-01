using FixMyCampus.Domain.Constants;
using FixMyCampus.Domain.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace FixMyCampus.Infrastructure.Identity;

public static class IdentitySeeder
{
    public static async Task SeedAsync(
        RoleManager<IdentityRole>    roleManager,
        UserManager<ApplicationUser> userManager,
        IConfiguration               configuration,
        ILogger                      logger)
    {
        await SeedRolesAsync(roleManager, logger);
        await SeedSystemAdminAsync(userManager, configuration, logger);
    }

    private static async Task SeedRolesAsync(
        RoleManager<IdentityRole> roleManager,
        ILogger                   logger)
    {
        // Seed all current roles
        string[] currentRoles =
        [
            AppRoles.SystemAdmin,
            AppRoles.CentralAdmin,
            AppRoles.CampusAdmin,
            AppRoles.Technician,
            AppRoles.Staff,
            AppRoles.Student
        ];

        foreach (var roleName in currentRoles)
        {
            if (!await roleManager.RoleExistsAsync(roleName))
            {
                var result = await roleManager.CreateAsync(new IdentityRole(roleName));
                if (result.Succeeded)
                    logger.LogInformation("Created role '{Role}'.", roleName);
                else
                    logger.LogError("Failed to create role '{Role}': {Errors}",
                        roleName, string.Join(", ", result.Errors.Select(e => e.Description)));
            }
        }

        // Retire the legacy Administrator role only if it has no members.
        // If members exist they must be manually migrated to CentralAdmin or CampusAdmin
        // before the role can be removed — do NOT auto-elevate to CentralAdmin.
        const string legacyRole = "Administrator";
        if (await roleManager.RoleExistsAsync(legacyRole))
        {
            var legacyRoleEntity = await roleManager.FindByNameAsync(legacyRole);
            if (legacyRoleEntity is not null)
            {
                // Soft-warn: administrators need to manually reassign any existing members
                logger.LogWarning(
                    "Legacy role '{Role}' still exists. If it has members, manually assign " +
                    "them to CentralAdmin or CampusAdmin, then remove the role.",
                    legacyRole);
            }
        }
    }

    private static async Task SeedSystemAdminAsync(
        UserManager<ApplicationUser> userManager,
        IConfiguration               configuration,
        ILogger                      logger)
    {
        var email        = configuration["SeedAdmin:Email"];
        var password     = configuration["SeedAdmin:Password"];
        var firstName    = configuration["SeedAdmin:FirstName"]    ?? "System";
        var lastName     = configuration["SeedAdmin:LastName"]     ?? "Admin";
        var universityId = configuration["SeedAdmin:UniversityId"] ?? "SYS-0001";

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            logger.LogWarning("SeedAdmin:Email or SeedAdmin:Password is not configured. Skipping system admin seed.");
            return;
        }

        var existing = await userManager.FindByEmailAsync(email);
        if (existing is not null)
        {
            logger.LogInformation("SystemAdmin user already exists. Skipping seed.");
            return;
        }

        var admin = new ApplicationUser
        {
            UserName       = email,
            Email          = email,
            FirstName      = firstName,
            LastName       = lastName,
            UniversityId   = universityId,
            AccountStatus  = AccountStatus.Active,
            EmailConfirmed = true
        };

        var createResult = await userManager.CreateAsync(admin, password);
        if (!createResult.Succeeded)
        {
            var errors = string.Join(", ", createResult.Errors.Select(e => e.Description));
            logger.LogError("Failed to create SystemAdmin user: {Errors}", errors);
            return;
        }

        var roleResult = await userManager.AddToRoleAsync(admin, AppRoles.SystemAdmin);
        if (!roleResult.Succeeded)
        {
            var errors = string.Join(", ", roleResult.Errors.Select(e => e.Description));
            logger.LogError("Failed to assign SystemAdmin role: {Errors}", errors);
            return;
        }

        logger.LogInformation("SystemAdmin user '{Email}' created successfully.", email);
    }
}

