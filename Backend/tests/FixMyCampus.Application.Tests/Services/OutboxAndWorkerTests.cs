using System.Text.Json;
using FixMyCampus.Application.DTOs.Notifications;
using FixMyCampus.Application.Interfaces.Notifications;
using FixMyCampus.Application.Tests.Common;
using FixMyCampus.Domain.Common;
using FixMyCampus.Domain.Entities;
using FixMyCampus.Domain.Enums;
using FixMyCampus.Infrastructure.Persistence;
using FixMyCampus.Infrastructure.Services.Notifications;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace FixMyCampus.Application.Tests.Services;

public class TestEmailSender : IEmailSender
{
    public List<(string To, string Subject, string Body)> SentEmails { get; } = [];

    public Task SendEmailAsync(string toEmail, string subject, string htmlBody, CancellationToken ct = default)
    {
        SentEmails.Add((toEmail, subject, htmlBody));
        return Task.CompletedTask;
    }
}

public class OutboxAndWorkerTests
{
    [Fact]
    public async Task EnqueueEventAsync_CreatesOutboxMessageInDatabase()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var outboxService = new OutboxService(context);

        var payload = new TicketNotificationPayload(
            TicketId: Guid.NewGuid(),
            TicketNumber: "TICK-100",
            Title: "Broken Window",
            Status: "Submitted",
            Priority: "High",
            RecipientUserId: Guid.NewGuid(),
            RecipientEmail: "student@campus.edu",
            RecipientName: "John Doe",
            Message: "Ticket was submitted",
            NotificationType: NotificationType.TicketSubmitted);

        // Act
        await outboxService.EnqueueEventAsync("TicketNotification", payload);

        // Assert
        var message = await context.OutboxMessages.FirstOrDefaultAsync();
        Assert.NotNull(message);
        Assert.Equal("TicketNotification", message.EventType);
        Assert.Null(message.ProcessedAtUtc);
        Assert.Contains("TICK-100", message.PayloadJson);
    }

    [Fact]
    public async Task OutboxProcessorWorker_ProcessesClaimedMessageAndCreatesNotificationAndEmail()
    {
        // Arrange
        var dbName = Guid.NewGuid().ToString();
        var testEmailSender = new TestEmailSender();

        var services = new ServiceCollection();
        services.AddDbContext<ApplicationDbContext>(opts => opts.UseInMemoryDatabase(dbName));
        services.AddSingleton<IEmailSender>(testEmailSender);
        var provider = services.BuildServiceProvider();

        var userId = Guid.NewGuid();
        var ticketId = Guid.NewGuid();

        using (var initScope = provider.CreateScope())
        {
            var ctx = initScope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var outboxService = new OutboxService(ctx);

            var payload = new TicketNotificationPayload(
                TicketId: ticketId,
                TicketNumber: "TICK-200",
                Title: "Leaking Sink",
                Status: "Approved",
                Priority: "Critical",
                RecipientUserId: userId,
                RecipientEmail: "reporter@campus.edu",
                RecipientName: "Alice Smith",
                Message: "Your ticket was approved",
                NotificationType: NotificationType.TicketApproved);

            await outboxService.EnqueueEventAsync("TicketNotification", payload);
        }

        var worker = new OutboxProcessorWorker(
            provider.GetRequiredService<IServiceScopeFactory>(),
            NullLogger<OutboxProcessorWorker>.Instance);

        // Act
        await worker.ProcessBatchAsync(CancellationToken.None);

        // Assert
        using (var verifyScope = provider.CreateScope())
        {
            var ctx = verifyScope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var msg = await ctx.OutboxMessages.FirstAsync();
            Assert.NotNull(msg.ProcessedAtUtc);
            Assert.Null(msg.ClaimedAtUtc); // Released after successful processing
            Assert.Null(msg.ClaimedByWorkerId);

            var notif = await ctx.Notifications.FirstOrDefaultAsync(n => n.UserId == userId);
            Assert.NotNull(notif);
            Assert.Equal(NotificationType.TicketApproved, notif.Type);
            Assert.Equal("Your ticket was approved", notif.Message);

            Assert.Single(testEmailSender.SentEmails);
            Assert.Equal("reporter@campus.edu", testEmailSender.SentEmails[0].To);
            Assert.Contains("Leaking Sink", testEmailSender.SentEmails[0].Subject);
        }
    }

    [Fact]
    public async Task OutboxProcessorWorker_RespectsDisabledEmailPreference()
    {
        // Arrange
        var dbName = Guid.NewGuid().ToString();
        var testEmailSender = new TestEmailSender();

        var services = new ServiceCollection();
        services.AddDbContext<ApplicationDbContext>(opts => opts.UseInMemoryDatabase(dbName));
        services.AddSingleton<IEmailSender>(testEmailSender);
        var provider = services.BuildServiceProvider();

        var userId = Guid.NewGuid();
        var ticketId = Guid.NewGuid();

        using (var initScope = provider.CreateScope())
        {
            var ctx = initScope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            // User disabled email notifications for TicketSubmitted
            ctx.NotificationPreferences.Add(new NotificationPreference(userId, NotificationChannel.Email, NotificationType.TicketSubmitted, false));

            var outboxService = new OutboxService(ctx);
            var payload = new TicketNotificationPayload(
                TicketId: ticketId,
                TicketNumber: "TICK-300",
                Title: "Power Outage",
                Status: "Submitted",
                Priority: "Critical",
                RecipientUserId: userId,
                RecipientEmail: "quiet@campus.edu",
                RecipientName: "Bob Ross",
                Message: "Ticket was submitted",
                NotificationType: NotificationType.TicketSubmitted);

            await outboxService.EnqueueEventAsync("TicketNotification", payload);
        }

        var worker = new OutboxProcessorWorker(
            provider.GetRequiredService<IServiceScopeFactory>(),
            NullLogger<OutboxProcessorWorker>.Instance);

        // Act
        await worker.ProcessBatchAsync(CancellationToken.None);

        // Assert
        using (var verifyScope = provider.CreateScope())
        {
            var ctx = verifyScope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var notif = await ctx.Notifications.FirstOrDefaultAsync(n => n.UserId == userId);
            Assert.NotNull(notif); // In-app notification still created
            Assert.Empty(testEmailSender.SentEmails); // Email suppressed per user preference
        }
    }

    [Fact]
    public async Task OutboxProcessorWorker_WithFutureNextAttempt_SkipsMessageUntilDue()
    {
        // Arrange
        var dbName = Guid.NewGuid().ToString();
        var services = new ServiceCollection();
        services.AddDbContext<ApplicationDbContext>(opts => opts.UseInMemoryDatabase(dbName));
        services.AddSingleton<IEmailSender>(new TestEmailSender());
        var provider = services.BuildServiceProvider();

        using (var initScope = provider.CreateScope())
        {
            var ctx = initScope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var msg = new OutboxMessage("TicketNotification", "{}", DateTimeOffset.UtcNow.AddMinutes(-10));
            // Record failure to simulate exponential backoff into the future
            msg.RecordFailure("Temporary SMTP network timeout");
            ctx.OutboxMessages.Add(msg);
            await ctx.SaveChangesAsync();

            Assert.NotNull(msg.NextAttemptAtUtc);
            Assert.True(msg.NextAttemptAtUtc > DateTimeOffset.UtcNow);
        }

        var worker = new OutboxProcessorWorker(
            provider.GetRequiredService<IServiceScopeFactory>(),
            NullLogger<OutboxProcessorWorker>.Instance);

        // Act
        await worker.ProcessBatchAsync(CancellationToken.None);

        // Assert - message was NOT claimed or processed because NextAttemptAtUtc is in the future
        using (var verifyScope = provider.CreateScope())
        {
            var ctx = verifyScope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var msg = await ctx.OutboxMessages.FirstAsync();
            Assert.Null(msg.ProcessedAtUtc);
            Assert.Null(msg.ClaimedAtUtc);
            Assert.Equal(1, msg.RetryCount);
        }
    }

    [Fact]
    public async Task SlaMonitorWorker_SubmittedTicketExceedsResponseTarget_EnqueuesResponseBreachToCampusAdmin()
    {
        // Arrange
        var dbName = Guid.NewGuid().ToString();
        var services = new ServiceCollection();
        services.AddDbContext<ApplicationDbContext>(opts => opts.UseInMemoryDatabase(dbName));
        services.AddScoped<IOutboxService, OutboxService>();
        var provider = services.BuildServiceProvider();

        var campusId = Guid.NewGuid();
        var buildingId = Guid.NewGuid();
        var categoryId = Guid.NewGuid();
        var reporterId = Guid.NewGuid();
        var campusAdminId = Guid.NewGuid();

        using (var initScope = provider.CreateScope())
        {
            var ctx = initScope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

            // Setup CampusAdmin access for the campus
            var adminAccess = new UserCampusAccess(
                userId: campusAdminId,
                campusId: campusId,
                accessType: CampusAccessType.CampusAdmin,
                grantedByUserId: Guid.NewGuid(),
                grantedAtUtc: DateTimeOffset.UtcNow.AddDays(-30));
            ctx.UserCampusAccesses.Add(adminAccess);

            // Create ticket with CreatedAt 3 hours ago (Critical response target default is 1 hour)
            var ticket = new Ticket(
                ticketNumber: "TICK-RESP-01",
                title: "Gas Leak In Chemistry Lab",
                description: "Urgent gas odor detected",
                reporterId: reporterId,
                campusId: campusId,
                buildingId: buildingId,
                room: "Room 302",
                categoryId: categoryId,
                priority: TicketPriority.Critical);

            ctx.Tickets.Add(ticket);
            ctx.Entry(ticket).Property(nameof(AuditableEntity.CreatedAt)).CurrentValue = DateTimeOffset.UtcNow.AddHours(-3);
            await ctx.SaveChangesAsync();
        }

        var worker = new FixMyCampus.Infrastructure.Services.Sla.SlaMonitorWorker(
            provider.GetRequiredService<IServiceScopeFactory>(),
            NullLogger<FixMyCampus.Infrastructure.Services.Sla.SlaMonitorWorker>.Instance);

        // Act
        await worker.SweepTicketsAsync(CancellationToken.None);

        // Assert
        using (var verifyScope = provider.CreateScope())
        {
            var ctx = verifyScope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var outboxMessages = await ctx.OutboxMessages.ToListAsync();
            Assert.NotEmpty(outboxMessages);

            var breachMsg = outboxMessages.FirstOrDefault(m => m.PayloadJson.Contains("RESPONSE SLA BREACH"));
            Assert.NotNull(breachMsg);
            Assert.Contains(campusAdminId.ToString(), breachMsg.PayloadJson);
            Assert.Contains("TICK-RESP-01", breachMsg.PayloadJson);
        }
    }

    [Fact]
    public async Task SlaMonitorWorker_ActiveTicketExceedsResolutionTarget_EnqueuesResolutionBreachToCampusAdmin()
    {
        // Arrange
        var dbName = Guid.NewGuid().ToString();
        var services = new ServiceCollection();
        services.AddDbContext<ApplicationDbContext>(opts => opts.UseInMemoryDatabase(dbName));
        services.AddScoped<IOutboxService, OutboxService>();
        var provider = services.BuildServiceProvider();

        var campusId = Guid.NewGuid();
        var buildingId = Guid.NewGuid();
        var categoryId = Guid.NewGuid();
        var campusAdminId = Guid.NewGuid();

        using (var initScope = provider.CreateScope())
        {
            var ctx = initScope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

            // Setup CampusAdmin access
            ctx.UserCampusAccesses.Add(new UserCampusAccess(
                campusAdminId,
                campusId,
                CampusAccessType.CampusAdmin,
                Guid.NewGuid(),
                DateTimeOffset.UtcNow.AddDays(-10)));

            // Approved ticket created 20 hours ago (Critical resolution target default is 12 hours)
            var ticket = new Ticket(
                "TICK-RES-02",
                "Transformer Failure",
                "Entire east wing lost electrical feed",
                Guid.NewGuid(),
                campusId,
                buildingId,
                "Basement",
                categoryId,
                TicketPriority.Critical);

            ticket.Approve();
            ctx.Tickets.Add(ticket);
            ctx.Entry(ticket).Property(nameof(AuditableEntity.CreatedAt)).CurrentValue = DateTimeOffset.UtcNow.AddHours(-20);
            await ctx.SaveChangesAsync();
        }

        var worker = new FixMyCampus.Infrastructure.Services.Sla.SlaMonitorWorker(
            provider.GetRequiredService<IServiceScopeFactory>(),
            NullLogger<FixMyCampus.Infrastructure.Services.Sla.SlaMonitorWorker>.Instance);

        // Act
        await worker.SweepTicketsAsync(CancellationToken.None);

        // Assert
        using (var verifyScope = provider.CreateScope())
        {
            var ctx = verifyScope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var outboxMessages = await ctx.OutboxMessages.ToListAsync();
            var breachMsg = outboxMessages.FirstOrDefault(m => m.PayloadJson.Contains("SLA BREACH ALERT"));
            Assert.NotNull(breachMsg);
            Assert.Contains(campusAdminId.ToString(), breachMsg.PayloadJson);
        }
    }

    [Fact]
    public async Task SlaMonitorWorker_AlertAlreadySent_DoesNotDuplicateOutboxEvent()
    {
        // Arrange
        var dbName = Guid.NewGuid().ToString();
        var services = new ServiceCollection();
        services.AddDbContext<ApplicationDbContext>(opts => opts.UseInMemoryDatabase(dbName));
        services.AddScoped<IOutboxService, OutboxService>();
        var provider = services.BuildServiceProvider();

        var campusId = Guid.NewGuid();
        var buildingId = Guid.NewGuid();
        var categoryId = Guid.NewGuid();
        var ticketId = Guid.NewGuid();
        var campusAdminId = Guid.NewGuid();

        using (var initScope = provider.CreateScope())
        {
            var ctx = initScope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

            ctx.UserCampusAccesses.Add(new UserCampusAccess(
                campusAdminId,
                campusId,
                CampusAccessType.CampusAdmin,
                Guid.NewGuid(),
                DateTimeOffset.UtcNow.AddDays(-10)));

            var ticket = new Ticket(
                "TICK-DUP-03",
                "Broken Water Main",
                "Flooding building A",
                Guid.NewGuid(),
                campusId,
                buildingId,
                "Basement",
                categoryId,
                TicketPriority.Critical);

            ticket.Approve();
            ctx.Tickets.Add(ticket);
            ctx.Entry(ticket).Property(nameof(AuditableEntity.CreatedAt)).CurrentValue = DateTimeOffset.UtcNow.AddHours(-30);

            // Record that an SLA Breach notification was ALREADY sent
            ctx.Notifications.Add(new Notification(
                campusAdminId,
                ticket.Id,
                NotificationType.SlaBreached,
                "SLA BREACH ALERT",
                "exceeded resolution target",
                "/tickets",
                DateTimeOffset.UtcNow.AddHours(-1)));

            await ctx.SaveChangesAsync();
        }

        var worker = new FixMyCampus.Infrastructure.Services.Sla.SlaMonitorWorker(
            provider.GetRequiredService<IServiceScopeFactory>(),
            NullLogger<FixMyCampus.Infrastructure.Services.Sla.SlaMonitorWorker>.Instance);

        // Act
        await worker.SweepTicketsAsync(CancellationToken.None);

        // Assert - no duplicate breach notification enqueued
        using (var verifyScope = provider.CreateScope())
        {
            var ctx = verifyScope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var outboxMessages = await ctx.OutboxMessages.ToListAsync();
            Assert.DoesNotContain(outboxMessages, m => m.PayloadJson.Contains("SLA BREACH ALERT"));
        }
    }
}
