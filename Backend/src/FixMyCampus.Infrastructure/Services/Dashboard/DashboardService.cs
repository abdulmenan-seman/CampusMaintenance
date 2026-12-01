using FixMyCampus.Application.DTOs.Dashboard;
using FixMyCampus.Application.DTOs.Maintenance;
using FixMyCampus.Application.DTOs.Tickets;
using FixMyCampus.Application.Interfaces.Dashboard;
using FixMyCampus.Domain.Constants;
using FixMyCampus.Domain.Enums;
using FixMyCampus.Infrastructure.Identity;
using FixMyCampus.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace FixMyCampus.Infrastructure.Services.Dashboard;

public class DashboardService(
    ApplicationDbContext context,
    UserManager<ApplicationUser>? userManager = null) : IDashboardService
{
    // -------------------------------------------------------------------------
    // 1. Reporter Dashboard (Spec §8.1)
    // -------------------------------------------------------------------------
    public async Task<ReporterDashboardDto> GetReporterDashboardAsync(string userId, CancellationToken ct = default)
    {
        if (!Guid.TryParse(userId, out var userGuid))
            throw new ArgumentException("Invalid user ID.", nameof(userId));

        var tickets = await context.Tickets
            .AsNoTracking()
            .Where(t => t.ReporterId == userGuid)
            .OrderByDescending(t => t.CreatedAt)
            .ToListAsync(ct);

        int totalSubmitted = tickets.Count;
        int awaitingReview = tickets.Count(t => t.Status == TicketStatus.Submitted);
        int inProgress = tickets.Count(t => t.Status == TicketStatus.InProgress || t.Status == TicketStatus.OnHold || t.Status == TicketStatus.Assigned);
        int resolved = tickets.Count(t => t.Status == TicketStatus.Resolved);
        int rejected = tickets.Count(t => t.Status == TicketStatus.Rejected);

        int unreadNotifs = await context.Notifications
            .AsNoTracking()
            .CountAsync(n => n.UserId == userGuid && !n.IsRead, ct);

        var recent = tickets.Take(5).Select(t => new TicketListDto(
            t.Id,
            t.TicketNumber,
            t.Title,
            t.Priority,
            t.Status,
            t.CampusId,
            t.CreatedAt)).ToList();

        return new ReporterDashboardDto(
            totalSubmitted,
            awaitingReview,
            inProgress,
            resolved,
            rejected,
            unreadNotifs,
            recent);
    }

    // -------------------------------------------------------------------------
    // 2. Technician Dashboard (Spec §8.2)
    // -------------------------------------------------------------------------
    public async Task<TechnicianDashboardDto> GetTechnicianDashboardAsync(string userId, CancellationToken ct = default)
    {
        if (!Guid.TryParse(userId, out var userGuid))
            throw new ArgumentException("Invalid user ID.", nameof(userId));

        var techProfile = await context.TechnicianProfiles
            .AsNoTracking()
            .FirstOrDefaultAsync(tp => tp.UserId == userGuid, ct)
            ?? throw new KeyNotFoundException("Technician profile not found for the current user.");

        var activeAssignments = await (
            from a in context.TicketAssignments.AsNoTracking()
            join t in context.Tickets.AsNoTracking() on a.TicketId equals t.Id
            join b in context.Buildings.AsNoTracking() on t.BuildingId equals b.Id
            join c in context.Campuses.AsNoTracking() on t.CampusId equals c.Id
            where a.TechnicianProfileId == techProfile.Id &&
                  t.Status != TicketStatus.Resolved &&
                  t.Status != TicketStatus.Rejected
            orderby t.Priority descending, t.CreatedAt ascending
            select new TechnicianAssignmentSummaryDto(
                a.Id,
                t.Id,
                t.TicketNumber,
                t.Title,
                t.Priority,
                t.Status,
                a.AssignmentStatus,
                c.Name,
                b.Name,
                t.Room ?? string.Empty,
                a.AssignedAtUtc)
        ).ToListAsync(ct);

        int activeCount = activeAssignments.Count;
        int criticalCount = activeAssignments.Count(x => x.Priority == TicketPriority.Critical);
        int highCount = activeAssignments.Count(x => x.Priority == TicketPriority.High);
        int inProgressCount = activeAssignments.Count(x => x.TicketStatus == TicketStatus.InProgress);
        int onHoldCount = activeAssignments.Count(x => x.TicketStatus == TicketStatus.OnHold);
        int pendingVerificationCount = activeAssignments.Count(x => x.AssignmentStatus == AssignmentStatus.CompletionSubmitted);

        return new TechnicianDashboardDto(
            activeCount,
            criticalCount,
            highCount,
            inProgressCount,
            onHoldCount,
            pendingVerificationCount,
            activeAssignments);
    }

    // -------------------------------------------------------------------------
    // 3. Campus Administrator Dashboard (Spec §8.3)
    // -------------------------------------------------------------------------
    public async Task<CampusAdminDashboardDto> GetCampusAdminDashboardAsync(string userId, Guid? campusId = null, CancellationToken ct = default)
    {
        if (!Guid.TryParse(userId, out var userGuid))
            throw new ArgumentException("Invalid user ID.", nameof(userId));

        // Resolve campus
        Guid targetCampusId;
        if (campusId.HasValue && campusId.Value != Guid.Empty)
        {
            targetCampusId = campusId.Value;

            // Enforce campus multi-tenancy isolation (§2.4, §20.3):
            // Unless caller is a global administrator (SystemAdmin/CentralAdmin),
            // they must hold active UserCampusAccess for targetCampusId.
            bool isGlobalAdmin = false;
            if (userManager != null)
            {
                var user = await userManager.FindByIdAsync(userId);
                if (user != null)
                {
                    isGlobalAdmin = await userManager.IsInRoleAsync(user, AppRoles.SystemAdmin)
                        || await userManager.IsInRoleAsync(user, AppRoles.CentralAdmin);
                }
            }

            if (!isGlobalAdmin)
            {
                var hasAccess = await context.UserCampusAccesses.AsNoTracking()
                    .AnyAsync(u => u.UserId == userGuid && u.CampusId == targetCampusId && u.IsActive && u.AccessType == CampusAccessType.CampusAdmin, ct);

                if (!hasAccess)
                    throw new UnauthorizedAccessException($"You do not have administrative authority for campus '{targetCampusId}'.");
            }
        }
        else
        {
            var userAccess = await context.UserCampusAccesses.AsNoTracking()
                .FirstOrDefaultAsync(u => u.UserId == userGuid && u.IsActive && u.AccessType == CampusAccessType.CampusAdmin, ct);

            if (userAccess != null)
            {
                targetCampusId = userAccess.CampusId;
            }
            else
            {
                bool isGlobalAdmin = false;
                if (userManager != null)
                {
                    var user = await userManager.FindByIdAsync(userId);
                    if (user != null)
                    {
                        isGlobalAdmin = await userManager.IsInRoleAsync(user, AppRoles.SystemAdmin)
                            || await userManager.IsInRoleAsync(user, AppRoles.CentralAdmin);
                    }
                }

                if (isGlobalAdmin)
                {
                    var defaultCampus = await context.Campuses.AsNoTracking()
                        .OrderBy(c => c.Name)
                        .FirstOrDefaultAsync(c => c.IsActive, ct);

                    if (defaultCampus == null)
                        throw new InvalidOperationException("No active campus found in the system.");

                    targetCampusId = defaultCampus.Id;
                }
                else
                {
                    throw new UnauthorizedAccessException("You are not assigned to administer any active campus.");
                }
            }
        }

        var campus = await context.Campuses.AsNoTracking().FirstOrDefaultAsync(c => c.Id == targetCampusId, ct)
            ?? throw new KeyNotFoundException($"Campus '{targetCampusId}' not found.");

        var tickets = await context.Tickets
            .AsNoTracking()
            .Where(t => t.CampusId == targetCampusId)
            .ToListAsync(ct);

        int totalTickets = tickets.Count;

        var byStatus = tickets
            .GroupBy(t => t.Status.ToString())
            .ToDictionary(g => g.Key, g => g.Count());

        var byPriority = tickets
            .GroupBy(t => t.Priority.ToString())
            .ToDictionary(g => g.Key, g => g.Count());

        int slaWarnings = await context.Notifications.AsNoTracking()
            .CountAsync(n => n.Type == NotificationType.SlaWarning &&
                            tickets.Select(t => t.Id).Contains(n.TicketId ?? Guid.Empty), ct);

        int slaBreaches = await context.Notifications.AsNoTracking()
            .CountAsync(n => n.Type == NotificationType.SlaBreached &&
                            tickets.Select(t => t.Id).Contains(n.TicketId ?? Guid.Empty), ct);

        int activeTechs = await context.TechnicianCampuses.AsNoTracking()
            .CountAsync(tc => tc.CampusId == targetCampusId && tc.AuthorizationStatus == TechnicianAuthorizationStatus.Active, ct);

        var resolvedTickets = tickets.Where(t => t.ResolvedAtUtc.HasValue).ToList();
        double? avgResolutionHours = resolvedTickets.Count > 0
            ? resolvedTickets.Average(t => (t.ResolvedAtUtc!.Value - t.CreatedAt).TotalHours)
            : null;

        return new CampusAdminDashboardDto(
            targetCampusId,
            campus.Name,
            totalTickets,
            byStatus,
            byPriority,
            slaWarnings,
            slaBreaches,
            activeTechs,
            avgResolutionHours);
    }

    // -------------------------------------------------------------------------
    // 4. Central Administrator Dashboard (Spec §8.4)
    // -------------------------------------------------------------------------
    public async Task<CentralAdminDashboardDto> GetCentralAdminDashboardAsync(CancellationToken ct = default)
    {
        var tickets = await (
            from t in context.Tickets.AsNoTracking()
            join c in context.Campuses.AsNoTracking() on t.CampusId equals c.Id
            select new { t.Status, t.Priority, CampusName = c.Name }
        ).ToListAsync(ct);

        int totalTickets = tickets.Count;

        var byCampus = tickets
            .GroupBy(x => x.CampusName)
            .ToDictionary(g => g.Key, g => g.Count());

        var byStatus = tickets
            .GroupBy(x => x.Status.ToString())
            .ToDictionary(g => g.Key, g => g.Count());

        var byPriority = tickets
            .GroupBy(x => x.Priority.ToString())
            .ToDictionary(g => g.Key, g => g.Count());

        int totalBreaches = await context.Notifications.AsNoTracking()
            .CountAsync(n => n.Type == NotificationType.SlaBreached, ct);

        int totalTechs = await context.TechnicianProfiles.AsNoTracking()
            .CountAsync(tp => tp.IsActive, ct);

        return new CentralAdminDashboardDto(
            totalTickets,
            byCampus,
            byStatus,
            byPriority,
            totalBreaches,
            totalTechs);
    }

    // -------------------------------------------------------------------------
    // 5. System Administrator Dashboard (Spec §8.5)
    // -------------------------------------------------------------------------
    public async Task<SystemAdminDashboardDto> GetSystemAdminDashboardAsync(CancellationToken ct = default)
    {
        int totalUsers = 0;
        int activeUsers = 0;
        int suspendedUsers = 0;

        if (userManager is not null)
        {
            var users = await userManager.Users.AsNoTracking().ToListAsync(ct);
            totalUsers = users.Count;
            activeUsers = users.Count(u => u.AccountStatus == AccountStatus.Active);
            suspendedUsers = users.Count(u => u.AccountStatus == AccountStatus.Suspended);
        }

        int outboxQueueLength = await context.OutboxMessages.AsNoTracking()
            .CountAsync(m => m.ProcessedAtUtc == null, ct);

        int outboxFailedCount = await context.OutboxMessages.AsNoTracking()
            .CountAsync(m => m.RetryCount >= 5, ct);

        var recentAudits = await context.AuditEvents
            .AsNoTracking()
            .OrderByDescending(ae => ae.OccurredAtUtc)
            .Take(10)
            .Select(ae => new AuditEventDto(
                ae.Id,
                ae.ActorUserId,
                ae.EventType,
                ae.ResourceType,
                ae.ResourceId,
                ae.Details,
                ae.IpAddress,
                ae.OccurredAtUtc))
            .ToListAsync(ct);

        return new SystemAdminDashboardDto(
            totalUsers,
            activeUsers,
            suspendedUsers,
            outboxQueueLength,
            outboxFailedCount,
            recentAudits);
    }
}
