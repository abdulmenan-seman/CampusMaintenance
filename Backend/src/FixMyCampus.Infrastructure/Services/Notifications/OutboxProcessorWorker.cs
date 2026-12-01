using System.Text.Json;
using FixMyCampus.Application.DTOs.Notifications;
using FixMyCampus.Application.Interfaces.Notifications;
using FixMyCampus.Domain.Entities;
using FixMyCampus.Domain.Enums;
using FixMyCampus.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace FixMyCampus.Infrastructure.Services.Notifications;

public class OutboxProcessorWorker(
    IServiceScopeFactory scopeFactory,
    ILogger<OutboxProcessorWorker> logger) : BackgroundService
{
    private readonly string _workerId = $"{Environment.MachineName}_{Guid.NewGuid():N}";

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation("OutboxProcessorWorker started with Worker ID: {WorkerId}", _workerId);

        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(5));

        while (!stoppingToken.IsCancellationRequested && await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await ProcessBatchAsync(stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Unhandled exception in OutboxProcessorWorker execution loop");
            }
        }

        logger.LogInformation("OutboxProcessorWorker stopped");
    }

    public async Task ProcessBatchAsync(CancellationToken ct = default)
    {
        using var scope = scopeFactory.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var emailSender = scope.ServiceProvider.GetRequiredService<IEmailSender>();
        var realTimeNotifier = scope.ServiceProvider.GetService<IRealTimeNotificationPublisher>();

        var now = DateTimeOffset.UtcNow;
        var staleThreshold = now.AddMinutes(-5);

        // 1. Atomically Claim Messages with Exponential Backoff Check (Spec §19.2)
        var messages = await context.OutboxMessages
            .Where(m => m.ProcessedAtUtc == null && m.RetryCount < 5 &&
                       (m.NextAttemptAtUtc == null || m.NextAttemptAtUtc <= now) &&
                       (m.ClaimedAtUtc == null || m.ClaimedAtUtc < staleThreshold))
            .OrderBy(m => m.CreatedAtUtc)
            .Take(20)
            .ToListAsync(ct);

        if (messages.Count == 0)
            return;

        foreach (var msg in messages)
        {
            msg.Claim(_workerId, now);
        }
        await context.SaveChangesAsync(ct);

        // 2. Process each claimed message
        foreach (var msg in messages)
        {
            try
            {
                await ProcessSingleMessageAsync(msg, context, emailSender, realTimeNotifier, ct);
                msg.MarkProcessed(DateTimeOffset.UtcNow);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Failed to process OutboxMessage ID {MessageId} (EventType: {EventType})", msg.Id, msg.EventType);
                msg.RecordFailure(ex.Message);
            }
        }

        await context.SaveChangesAsync(ct);
    }

    private static async Task ProcessSingleMessageAsync(
        OutboxMessage msg,
        ApplicationDbContext context,
        IEmailSender emailSender,
        IRealTimeNotificationPublisher? realTimeNotifier,
        CancellationToken ct)
    {
        if (msg.EventType == "TicketNotification")
        {
            var payload = JsonSerializer.Deserialize<TicketNotificationPayload>(msg.PayloadJson)
                ?? throw new InvalidOperationException($"Invalid payload format for message {msg.Id}");

            // 1. Create In-App Notification (Spec §6 & §11.4)
            var notification = new Notification(
                userId: payload.RecipientUserId,
                ticketId: payload.TicketId,
                type: payload.NotificationType,
                title: $"Ticket #{payload.TicketNumber}: {payload.NotificationType}",
                message: payload.Message,
                targetUrl: payload.TargetUrl ?? $"/tickets/{payload.TicketId}",
                createdAtUtc: DateTimeOffset.UtcNow);

            context.Notifications.Add(notification);

            // Real-Time SignalR Push (Spec §15.1, §6.3)
            if (realTimeNotifier != null)
            {
                try
                {
                    await realTimeNotifier.PublishNotificationAsync(payload.RecipientUserId, new
                    {
                        id = notification.Id,
                        ticketId = notification.TicketId,
                        type = notification.Type.ToString(),
                        title = notification.Title,
                        message = notification.Message,
                        targetUrl = notification.TargetUrl,
                        createdAtUtc = notification.CreatedAtUtc,
                        isRead = notification.IsRead
                    }, ct);
                }
                catch
                {
                    // Non-blocking real-time delivery
                }
            }

            // 2. Check User Preference for Email (Spec §6.4)
            var emailPref = await context.NotificationPreferences.AsNoTracking()
                .FirstOrDefaultAsync(p => p.UserId == payload.RecipientUserId &&
                                         p.Channel == NotificationChannel.Email &&
                                         p.Type == payload.NotificationType, ct);

            bool sendEmail = emailPref?.IsEnabled ?? true; // Default true if not explicitly disabled

            var toEmail = payload.RecipientEmail;
            if (string.IsNullOrWhiteSpace(toEmail))
            {
                var recipientIdStr = payload.RecipientUserId.ToString();
                var recipientUser = await context.Users.AsNoTracking()
                    .FirstOrDefaultAsync(u => u.Id == recipientIdStr, ct);
                toEmail = recipientUser?.Email ?? string.Empty;
            }

            if (sendEmail && !string.IsNullOrWhiteSpace(toEmail))
            {
                var delivery = new NotificationDelivery(notification.Id, NotificationChannel.Email);
                context.NotificationDeliveries.Add(delivery);

                try
                {
                    var htmlBody = BuildHtmlEmail(payload);
                    await emailSender.SendEmailAsync(
                        toEmail: toEmail,
                        subject: $"[FixMyCampus] {payload.Title} - {payload.NotificationType}",
                        htmlBody: htmlBody,
                        ct: ct);

                    delivery.MarkSent(DateTimeOffset.UtcNow);
                }
                catch (Exception ex)
                {
                    delivery.RecordFailure(ex.Message);
                }
            }
        }
        else if (msg.EventType == "UserWelcomeNotification")
        {
            var payload = JsonSerializer.Deserialize<UserWelcomeNotificationPayload>(msg.PayloadJson)
                ?? throw new InvalidOperationException($"Invalid payload format for message {msg.Id}");

            if (payload.UserId != Guid.Empty && !string.IsNullOrWhiteSpace(payload.Email))
            {
                var notification = new Notification(
                    userId: payload.UserId,
                    ticketId: null,
                    type: NotificationType.TicketSubmitted,
                    title: "Welcome to FixMyCampus!",
                    message: "Your account is active. Please update your temporary password on first sign-in.",
                    targetUrl: "/profile/change-password",
                    createdAtUtc: DateTimeOffset.UtcNow);

                context.Notifications.Add(notification);

                if (realTimeNotifier != null)
                {
                    try
                    {
                        await realTimeNotifier.PublishNotificationAsync(payload.UserId, new
                        {
                            id = notification.Id,
                            ticketId = notification.TicketId,
                            type = notification.Type.ToString(),
                            title = notification.Title,
                            message = notification.Message,
                            targetUrl = notification.TargetUrl,
                            createdAtUtc = notification.CreatedAtUtc,
                            isRead = notification.IsRead
                        }, ct);
                    }
                    catch
                    {
                        // Non-blocking real-time delivery
                    }
                }

                var delivery = new NotificationDelivery(notification.Id, NotificationChannel.Email);
                context.NotificationDeliveries.Add(delivery);

                try
                {
                    var htmlBody = BuildWelcomeHtmlEmail(payload);
                    await emailSender.SendEmailAsync(
                        toEmail: payload.Email,
                        subject: "[FixMyCampus] Welcome to FixMyCampus – Your Account Credentials",
                        htmlBody: htmlBody,
                        ct: ct);

                    delivery.MarkSent(DateTimeOffset.UtcNow);
                }
                catch (Exception ex)
                {
                    delivery.RecordFailure(ex.Message);
                }
            }
        }
    }

    private static string BuildWelcomeHtmlEmail(UserWelcomeNotificationPayload p)
    {
        return $@"<!DOCTYPE html>
<html>
<head>
    <meta charset='utf-8'/>
    <style>
        body {{ font-family: -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, Helvetica, Arial, sans-serif; background-color: #f4f6f8; margin: 0; padding: 20px; }}
        .card {{ background-color: #ffffff; border-radius: 8px; max-width: 600px; margin: 0 auto; padding: 30px; box-shadow: 0 2px 4px rgba(0,0,0,0.1); border-top: 4px solid #2b6cb0; }}
        .header {{ border-bottom: 1px solid #e2e8f0; padding-bottom: 15px; margin-bottom: 20px; }}
        .title {{ font-size: 22px; font-weight: bold; color: #1a202c; margin: 0; }}
        .badge {{ display: inline-block; padding: 4px 10px; border-radius: 12px; font-size: 12px; font-weight: bold; background-color: #ebf8ff; color: #2b6cb0; margin-top: 8px; }}
        .content {{ color: #4a5568; line-height: 1.6; font-size: 15px; }}
        .box {{ background-color: #edf2f7; border-left: 4px solid #3182ce; border-radius: 4px; padding: 16px; margin: 20px 0; }}
        .field {{ margin: 6px 0; font-size: 14px; }}
        .field strong {{ color: #2d3748; display: inline-block; width: 160px; }}
        .code {{ font-family: monospace; background-color: #e2e8f0; padding: 2px 6px; border-radius: 4px; font-weight: bold; color: #c53030; font-size: 14px; }}
        .notice {{ background-color: #fffaf0; border: 1px solid #feebc8; border-radius: 4px; padding: 12px; color: #c05621; font-size: 13px; margin-top: 15px; }}
        .footer {{ font-size: 12px; color: #a0aec0; border-top: 1px solid #e2e8f0; padding-top: 15px; margin-top: 30px; text-align: center; }}
    </style>
</head>
<body>
    <div class='card'>
        <div class='header'>
            <h1 class='title'>Welcome to FixMyCampus!</h1>
            <span class='badge'>{p.Role} Account</span>
        </div>
        <div class='content'>
            <p>Hello <strong>{p.FirstName} {p.LastName}</strong>,</p>
            <p>An authorized administrator has provisioned your account for the <strong>FixMyCampus Maintenance &amp; Operations Portal</strong>.</p>
            
            <div class='box'>
                <div class='field'><strong>University ID:</strong> {p.UniversityId}</div>
                <div class='field'><strong>Login Email:</strong> {p.Email}</div>
                <div class='field'><strong>Assigned Role:</strong> {p.Role}</div>
                <div class='field'><strong>Temporary Password:</strong> <span class='code'>{p.TemporaryPassword}</span></div>
            </div>

            <div class='notice'>
                <strong>Important Security Notice:</strong> This is a one-time temporary password. You will be prompted to change it immediately upon your first sign-in.
            </div>
        </div>
        <div class='footer'>
            FixMyCampus Automated Administration &bull; University Facility Management
        </div>
    </div>
</body>
</html>";
    }

    private static string BuildHtmlEmail(TicketNotificationPayload p)
    {
        return $@"<!DOCTYPE html>
<html>
<head>
    <meta charset='utf-8'/>
    <style>
        body {{ font-family: -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, Helvetica, Arial, sans-serif; background-color: #f4f6f8; margin: 0; padding: 20px; }}
        .card {{ background-color: #ffffff; border-radius: 8px; max-width: 600px; margin: 0 auto; padding: 30px; box-shadow: 0 2px 4px rgba(0,0,0,0.1); }}
        .header {{ border-bottom: 2px solid #e1e4e8; padding-bottom: 15px; margin-bottom: 20px; }}
        .title {{ font-size: 20px; font-weight: bold; color: #1a202c; margin: 0; }}
        .badge {{ display: inline-block; padding: 4px 10px; border-radius: 12px; font-size: 12px; font-weight: bold; background-color: #ebf8ff; color: #2b6cb0; margin-top: 8px; }}
        .content {{ color: #4a5568; line-height: 1.6; margin: 20px 0; }}
        .footer {{ font-size: 12px; color: #a0aec0; border-top: 1px solid #e2e8f0; padding-top: 15px; margin-top: 30px; text-align: center; }}
    </style>
</head>
<body>
    <div class='card'>
        <div class='header'>
            <h1 class='title'>FixMyCampus Notification</h1>
            <span class='badge'>{p.NotificationType}</span>
        </div>
        <div class='content'>
            <p>Hello <strong>{p.RecipientName}</strong>,</p>
            <p>{p.Message}</p>
            <p><strong>Ticket Number:</strong> {p.TicketNumber}<br/>
            <strong>Title:</strong> {p.Title}<br/>
            <strong>Priority:</strong> {p.Priority}<br/>
            <strong>Status:</strong> {p.Status}</p>
        </div>
        <div class='footer'>
            FixMyCampus Automated Notification System &bull; Please do not reply directly to this email.
        </div>
    </div>
</body>
</html>";
    }
}
