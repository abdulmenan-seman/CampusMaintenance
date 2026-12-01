using FixMyCampus.Application.DTOs.Notifications;
using FixMyCampus.Application.Interfaces.Notifications;
using FixMyCampus.Domain.Entities;
using FixMyCampus.Domain.Enums;
using FixMyCampus.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace FixMyCampus.Infrastructure.Services.Sla;

public class SlaMonitorWorker(
    IServiceScopeFactory scopeFactory,
    ILogger<SlaMonitorWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation("SlaMonitorWorker started");

        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(60));

        while (!stoppingToken.IsCancellationRequested && await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await SweepTicketsAsync(stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Unhandled exception in SlaMonitorWorker execution loop");
            }
        }

        logger.LogInformation("SlaMonitorWorker stopped");
    }

    public async Task SweepTicketsAsync(CancellationToken ct = default)
    {
        using var scope = scopeFactory.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var outboxService = scope.ServiceProvider.GetRequiredService<IOutboxService>();

        var activeTickets = await context.Tickets
            .Where(t => t.Status != TicketStatus.Resolved &&
                       t.Status != TicketStatus.Rejected)
            .ToListAsync(ct);

        if (activeTickets.Count == 0)
            return;

        var policies = await context.SlaPolicies
            .AsNoTracking()
            .Where(p => p.IsActive)
            .ToListAsync(ct);

        var now = DateTimeOffset.UtcNow;

        foreach (var ticket in activeTickets)
        {
            // Find most specific SLA policy or fallback to priority default (§7.2)
            var matchedPolicy = policies
                .Where(p => p.Priority == ticket.Priority &&
                           (p.CampusId == null || p.CampusId == ticket.CampusId) &&
                           (p.CategoryId == null || p.CategoryId == ticket.CategoryId))
                .OrderByDescending(p => p.CampusId == ticket.CampusId && p.CategoryId == ticket.CategoryId)
                .ThenByDescending(p => p.CampusId == ticket.CampusId)
                .ThenByDescending(p => p.CategoryId == ticket.CategoryId)
                .FirstOrDefault();

            // Resolve operational recipients for this campus (§7.4)
            var campusAdminIds = await context.UserCampusAccesses
                .Where(a => a.CampusId == ticket.CampusId && a.IsActive && a.AccessType == CampusAccessType.CampusAdmin)
                .Select(a => a.UserId)
                .ToListAsync(ct);

            var escalationRecipients = campusAdminIds.Count > 0
                ? campusAdminIds
                : new List<Guid> { ticket.ReporterId };

            // ── 1. Response Target Monitoring (§7.2, §7.4) ──────────────────────
            if (ticket.Status == TicketStatus.Submitted)
            {
                int responseHours = matchedPolicy?.ResponseTargetHours ?? GetDefaultResponseHours(ticket.Priority);
                var responseDeadline = ticket.CreatedAt.AddHours(responseHours);

                if (now > responseDeadline)
                {
                    bool responseBreachAlreadySent = await context.Notifications.AnyAsync(
                        n => n.TicketId == ticket.Id && n.Type == NotificationType.SlaBreached && n.Message.Contains("response target"), ct);

                    if (!responseBreachAlreadySent)
                    {
                        logger.LogWarning("Ticket #{TicketNumber} has BREACHED its SLA response target of {Hours} hours in triage!", ticket.TicketNumber, responseHours);

                        foreach (var adminId in escalationRecipients)
                        {
                            await outboxService.EnqueueEventAsync("TicketNotification", new TicketNotificationPayload(
                                TicketId: ticket.Id,
                                TicketNumber: ticket.TicketNumber,
                                Title: ticket.Title,
                                Status: ticket.Status.ToString(),
                                Priority: ticket.Priority.ToString(),
                                RecipientUserId: adminId,
                                RecipientEmail: string.Empty,
                                RecipientName: "Campus Operations",
                                Message: $"RESPONSE SLA BREACH: Ticket #{ticket.TicketNumber} has remained in triage beyond the {responseHours}-hour response target.",
                                NotificationType: NotificationType.SlaBreached), ct);
                        }
                    }
                }
            }

            // ── 2. Critical Unassigned Escalation (§7.4 L1265) ──────────────────
            if (ticket.Priority == TicketPriority.Critical &&
               (ticket.Status == TicketStatus.Submitted || ticket.Status == TicketStatus.Approved))
            {
                bool criticalAlertSent = await context.Notifications.AnyAsync(
                    n => n.TicketId == ticket.Id && n.Type == NotificationType.SlaWarning && n.Message.Contains("urgent dispatch"), ct);

                if (!criticalAlertSent && (now - ticket.CreatedAt).TotalHours >= 1)
                {
                    logger.LogWarning("Critical Ticket #{TicketNumber} remains unassigned after 1 hour!", ticket.TicketNumber);

                    foreach (var adminId in escalationRecipients)
                    {
                        await outboxService.EnqueueEventAsync("TicketNotification", new TicketNotificationPayload(
                            TicketId: ticket.Id,
                            TicketNumber: ticket.TicketNumber,
                            Title: ticket.Title,
                            Status: ticket.Status.ToString(),
                            Priority: ticket.Priority.ToString(),
                            RecipientUserId: adminId,
                            RecipientEmail: string.Empty,
                            RecipientName: "Campus Operations",
                            Message: $"CRITICAL UNASSIGNED ALERT: Ticket #{ticket.TicketNumber} requires urgent dispatch.",
                            NotificationType: NotificationType.SlaWarning), ct);
                    }
                }
            }

            // ── 3. OnHold Duration Escalation (§7.4 L1266) ──────────────────────
            if (ticket.Status == TicketStatus.OnHold)
            {
                bool onHoldAlertSent = await context.Notifications.AnyAsync(
                    n => n.TicketId == ticket.Id && n.Type == NotificationType.SlaWarning && n.Message.Contains("on hold for over 72 hours"), ct);

                var holdDuration = now - (ticket.UpdatedAt ?? ticket.CreatedAt);
                if (!onHoldAlertSent && holdDuration.TotalHours >= 72)
                {
                    logger.LogWarning("Ticket #{TicketNumber} has been OnHold for {Hours:F0} hours, exceeding the allowed duration.", ticket.TicketNumber, holdDuration.TotalHours);

                    foreach (var adminId in escalationRecipients)
                    {
                        await outboxService.EnqueueEventAsync("TicketNotification", new TicketNotificationPayload(
                            TicketId: ticket.Id,
                            TicketNumber: ticket.TicketNumber,
                            Title: ticket.Title,
                            Status: ticket.Status.ToString(),
                            Priority: ticket.Priority.ToString(),
                            RecipientUserId: adminId,
                            RecipientEmail: string.Empty,
                            RecipientName: "Campus Operations",
                            Message: $"ON-HOLD ESCALATION: Ticket #{ticket.TicketNumber} has been paused on hold for over 72 hours.",
                            NotificationType: NotificationType.SlaWarning), ct);
                    }
                }
            }

            // ── 4. Resolution Target Monitoring (§7.2, §7.3) ────────────────────
            int resolutionHours = matchedPolicy?.ResolutionTargetHours ?? GetDefaultResolutionHours(ticket.Priority);
            int warningPercentage = matchedPolicy?.WarningThresholdPercentage ?? 75;

            var resolutionDeadline = ticket.CreatedAt.AddHours(resolutionHours);
            var totalDuration = resolutionDeadline - ticket.CreatedAt;
            var elapsedDuration = now - ticket.CreatedAt;

            double elapsedPercentage = (elapsedDuration.TotalSeconds / totalDuration.TotalSeconds) * 100.0;

            // SLA Resolution Breach Check
            if (now > resolutionDeadline)
            {
                bool breachAlreadySent = await context.Notifications.AnyAsync(
                    n => n.TicketId == ticket.Id && n.Type == NotificationType.SlaBreached && n.Message.Contains("resolution target"), ct);

                if (!breachAlreadySent)
                {
                    logger.LogWarning("Ticket #{TicketNumber} has BREACHED its SLA resolution target of {Hours} hours!", ticket.TicketNumber, resolutionHours);

                    foreach (var adminId in escalationRecipients)
                    {
                        await outboxService.EnqueueEventAsync("TicketNotification", new TicketNotificationPayload(
                            TicketId: ticket.Id,
                            TicketNumber: ticket.TicketNumber,
                            Title: ticket.Title,
                            Status: ticket.Status.ToString(),
                            Priority: ticket.Priority.ToString(),
                            RecipientUserId: adminId,
                            RecipientEmail: string.Empty,
                            RecipientName: "Campus Operations",
                            Message: $"SLA BREACH ALERT: Ticket #{ticket.TicketNumber} has exceeded its resolution target of {resolutionHours} hours.",
                            NotificationType: NotificationType.SlaBreached), ct);
                    }
                }
            }
            // SLA Resolution Warning Check
            else if (elapsedPercentage >= warningPercentage)
            {
                bool warningAlreadySent = await context.Notifications.AnyAsync(
                    n => n.TicketId == ticket.Id && n.Type == NotificationType.SlaWarning && n.Message.Contains("resolution window"), ct);

                if (!warningAlreadySent)
                {
                    logger.LogInformation("Ticket #{TicketNumber} reached {Pct:F0}% of its SLA resolution window.", ticket.TicketNumber, elapsedPercentage);

                    foreach (var adminId in escalationRecipients)
                    {
                        await outboxService.EnqueueEventAsync("TicketNotification", new TicketNotificationPayload(
                            TicketId: ticket.Id,
                            TicketNumber: ticket.TicketNumber,
                            Title: ticket.Title,
                            Status: ticket.Status.ToString(),
                            Priority: ticket.Priority.ToString(),
                            RecipientUserId: adminId,
                            RecipientEmail: string.Empty,
                            RecipientName: "Campus Operations",
                            Message: $"SLA WARNING: Ticket #{ticket.TicketNumber} has reached {warningPercentage}% of its SLA resolution window.",
                            NotificationType: NotificationType.SlaWarning), ct);
                    }
                }
            }
        }
    }

    private static int GetDefaultResponseHours(TicketPriority priority) => priority switch
    {
        TicketPriority.Critical => 1,
        TicketPriority.High => 2,
        TicketPriority.Medium => 4,
        TicketPriority.Low => 8,
        _ => 4
    };

    private static int GetDefaultResolutionHours(TicketPriority priority) => priority switch
    {
        TicketPriority.Critical => 12,
        TicketPriority.High => 24,
        TicketPriority.Medium => 48,
        TicketPriority.Low => 96,
        _ => 48
    };
}
