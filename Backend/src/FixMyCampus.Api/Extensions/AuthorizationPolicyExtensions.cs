using FixMyCampus.Domain.Constants;
using Microsoft.Extensions.DependencyInjection;

namespace FixMyCampus.Api.Extensions;

public static class AuthorizationPolicyExtensions
{
    public static IServiceCollection AddAuthorizationPolicies(this IServiceCollection services)
    {
        services.AddAuthorization(options =>
        {
            // ── Platform ───────────────────────────────────────────────────────
            options.AddPolicy("RequireSystemAdmin", policy =>
                policy.RequireAuthenticatedUser()
                      .RequireRole(AppRoles.SystemAdmin));

            // ── Cross-campus management ────────────────────────────────────────
            options.AddPolicy("RequireCentralAdmin", policy =>
                policy.RequireAuthenticatedUser()
                      .RequireRole(AppRoles.SystemAdmin, AppRoles.CentralAdmin));

            // ── Capability: manage users ───────────────────────────────────────
            // SystemAdmin, CentralAdmin, CampusAdmin can create/suspend/delete users.
            // Campus scope is enforced by service-layer checks (Phase 2).
            options.AddPolicy("CanManageUsers", policy =>
                policy.RequireAuthenticatedUser()
                      .RequireRole(
                          AppRoles.SystemAdmin,
                          AppRoles.CentralAdmin,
                          AppRoles.CampusAdmin));

            // ── Capability: assign technicians to issues ───────────────────────
            // Enforces §2.6: SystemAdmin does not manage maintenance tickets directly.
            options.AddPolicy("CanAssignTechnicians", policy =>
                policy.RequireAuthenticatedUser()
                      .RequireRole(
                          AppRoles.CentralAdmin,
                          AppRoles.CampusAdmin));

            // ── Capability: work on / resolve tickets ──────────────────────────
            // Enforces §2.6: SystemAdmin does not approve, work on, or resolve tickets.
            options.AddPolicy("CanWorkOnTickets", policy =>
                policy.RequireAuthenticatedUser()
                      .RequireRole(
                          AppRoles.CentralAdmin,
                          AppRoles.CampusAdmin,
                          AppRoles.Technician));

            // ── Capability: raise / view own tickets ───────────────────────────
            options.AddPolicy("CanReportTickets", policy =>
                policy.RequireAuthenticatedUser());

            // ── General authenticated access ───────────────────────────────────
            options.AddPolicy("RequireAuthenticated", policy =>
                policy.RequireAuthenticatedUser());
        });

        return services;
    }
}

