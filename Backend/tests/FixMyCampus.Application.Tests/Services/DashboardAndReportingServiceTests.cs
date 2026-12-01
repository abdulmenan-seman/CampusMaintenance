using FixMyCampus.Application.DTOs.Reports;
using FixMyCampus.Application.Tests.Common;
using FixMyCampus.Domain.Entities;
using FixMyCampus.Domain.Enums;
using FixMyCampus.Infrastructure.Services.Dashboard;
using FixMyCampus.Infrastructure.Services.Reports;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace FixMyCampus.Application.Tests.Services;

public class DashboardAndReportingServiceTests
{
    [Fact]
    public async Task GetReporterDashboardAsync_ReturnsAccurateMetricsAndRecentTickets()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var reporterId = Guid.NewGuid();
        var campusId = Guid.NewGuid();
        var buildingId = Guid.NewGuid();
        var categoryId = Guid.NewGuid();

        var t1 = new Ticket("TICK-001", "Leak 1", "Desc", reporterId, campusId, buildingId, "101", categoryId, TicketPriority.Medium);
        var t2 = new Ticket("TICK-002", "Leak 2", "Desc", reporterId, campusId, buildingId, "102", categoryId, TicketPriority.High);
        t2.Approve();
        t2.MarkAssigned();
        t2.MarkInProgress();

        var n1 = new Notification(reporterId, t1.Id, NotificationType.TicketSubmitted, "Sub", "Msg", null, DateTimeOffset.UtcNow);

        context.Tickets.AddRange(t1, t2);
        context.Notifications.Add(n1);
        await context.SaveChangesAsync();

        var service = new DashboardService(context);

        // Act
        var dashboard = await service.GetReporterDashboardAsync(reporterId.ToString());

        // Assert
        Assert.Equal(2, dashboard.TotalSubmitted);
        Assert.Equal(1, dashboard.AwaitingReview);
        Assert.Equal(1, dashboard.InProgress);
        Assert.Equal(0, dashboard.Resolved);
        Assert.Equal(1, dashboard.UnreadNotificationCount);
        Assert.Equal(2, dashboard.RecentTickets.Count);
    }

    [Fact]
    public async Task GetCentralAdminDashboardAsync_AggregatesCrossCampusCounts()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var c1 = new Campus("North Campus", "NC", "City", "State", "12345");
        var c2 = new Campus("South Campus", "SC", "City", "State", "12345");
        context.Campuses.AddRange(c1, c2);
        await context.SaveChangesAsync();

        var b1 = new Building(c1.Id, "North Hall", "NH");
        var cat = new Category("HVAC");
        context.Buildings.Add(b1);
        context.Categories.Add(cat);
        await context.SaveChangesAsync();

        var t1 = new Ticket("T-1", "A", "Desc", Guid.NewGuid(), c1.Id, b1.Id, "1", cat.Id, TicketPriority.High);
        var t2 = new Ticket("T-2", "B", "Desc", Guid.NewGuid(), c2.Id, b1.Id, "2", cat.Id, TicketPriority.Low);
        context.Tickets.AddRange(t1, t2);
        await context.SaveChangesAsync();

        var service = new DashboardService(context);

        // Act
        var dashboard = await service.GetCentralAdminDashboardAsync();

        // Assert
        Assert.Equal(2, dashboard.TotalTickets);
        Assert.True(dashboard.TicketsByCampus.ContainsKey("North Campus"));
        Assert.True(dashboard.TicketsByCampus.ContainsKey("South Campus"));
    }

    [Fact]
    public async Task GetSystemAdminDashboardAsync_ReturnsOutboxCountsAndAuditLogs()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var msg1 = new OutboxMessage("Event1", "{}", DateTimeOffset.UtcNow);
        var msg2 = new OutboxMessage("Event2", "{}", DateTimeOffset.UtcNow);
        msg2.MarkProcessed(DateTimeOffset.UtcNow);
        context.OutboxMessages.AddRange(msg1, msg2);

        var audit = new AuditEvent(Guid.NewGuid(), "RoleChanged", "User", Guid.NewGuid(), "Changed to Admin", "127.0.0.1", DateTimeOffset.UtcNow);
        context.AuditEvents.Add(audit);
        await context.SaveChangesAsync();

        var service = new DashboardService(context);

        // Act
        var dashboard = await service.GetSystemAdminDashboardAsync();

        // Assert
        Assert.Equal(1, dashboard.OutboxQueueLength);
        Assert.Equal(0, dashboard.OutboxFailedCount);
        Assert.Single(dashboard.RecentAuditEvents);
        Assert.Equal("RoleChanged", dashboard.RecentAuditEvents[0].EventType);
    }

    [Fact]
    public async Task GetTicketReportAsync_FiltersTicketsCorrectly()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var campusId = Guid.NewGuid();
        var cat = new Category("Electrical");
        context.Categories.Add(cat);
        await context.SaveChangesAsync();

        var t1 = new Ticket("T1", "A", "Desc", Guid.NewGuid(), campusId, Guid.NewGuid(), "1", cat.Id, TicketPriority.Critical);
        var t2 = new Ticket("T2", "B", "Desc", Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "2", cat.Id, TicketPriority.Low);
        context.Tickets.AddRange(t1, t2);
        await context.SaveChangesAsync();

        var service = new ReportingService(context);
        var query = new TicketReportQuery(CampusId: campusId);

        // Act
        var report = await service.GetTicketReportAsync(query, Guid.NewGuid().ToString());

        // Assert
        Assert.Equal(1, report.TotalCount);
        Assert.Single(report.Items);
        Assert.Equal("T1", report.Items[0].TicketNumber);
    }

    [Fact]
    public async Task GetSlaReportAsync_CalculatesCompliancePercentage()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var campusId = Guid.NewGuid();
        var cat = new Category("Plumbing");
        context.Categories.Add(cat);

        // SlaPolicy: 10 hours resolution target for Low priority
        var policy = new SlaPolicy("Low Priority SLA", TicketPriority.Low, 5, 10, 80);
        context.SlaPolicies.Add(policy);
        await context.SaveChangesAsync();

        // Ticket 1: Resolved within 2 hours (Met)
        var t1 = new Ticket("T-MET", "Pipe", "Desc", Guid.NewGuid(), campusId, Guid.NewGuid(), "1", cat.Id, TicketPriority.Low);
        t1.Approve();
        t1.MarkAssigned();
        t1.MarkInProgress();

        // Ticket 2: Resolved after 20 hours (Breached)
        var t2 = new Ticket("T-BREACH", "Pipe", "Desc", Guid.NewGuid(), campusId, Guid.NewGuid(), "2", cat.Id, TicketPriority.Low);
        t2.Approve();
        t2.MarkAssigned();
        t2.MarkInProgress();

        context.Tickets.AddRange(t1, t2);
        await context.SaveChangesAsync();

        t1.MarkResolved(t1.CreatedAt.AddHours(2));
        t2.MarkResolved(t2.CreatedAt.AddHours(20));
        await context.SaveChangesAsync();

        var service = new ReportingService(context);
        var query = new SlaReportQuery(CampusId: campusId);

        // Act
        var report = await service.GetSlaReportAsync(query, Guid.NewGuid().ToString());

        // Assert
        Assert.Equal(2, report.TotalEvaluated);
        Assert.Equal(1, report.MetSlaCount);
        Assert.Equal(1, report.BreachedCount);
        Assert.Equal(50.0, report.CompliancePercentage);
        Assert.NotNull(report.AverageResolutionHours);
        Assert.Equal(11.0, report.AverageResolutionHours.Value);
    }
}
