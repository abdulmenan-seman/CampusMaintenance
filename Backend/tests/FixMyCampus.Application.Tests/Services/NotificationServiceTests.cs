using FixMyCampus.Application.DTOs.Notifications;
using FixMyCampus.Application.Tests.Common;
using FixMyCampus.Domain.Entities;
using FixMyCampus.Domain.Enums;
using FixMyCampus.Infrastructure.Services.Notifications;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace FixMyCampus.Application.Tests.Services;

public class NotificationServiceTests
{
    [Fact]
    public async Task GetMyNotificationsAsync_FiltersByUserAndUnreadOnly()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var user1 = Guid.NewGuid();
        var user2 = Guid.NewGuid();

        var n1 = new Notification(user1, null, NotificationType.TicketSubmitted, "Sub 1", "Msg 1", null, DateTimeOffset.UtcNow);
        var n2 = new Notification(user1, null, NotificationType.TicketApproved, "App 1", "Msg 2", null, DateTimeOffset.UtcNow);
        n2.MarkAsRead(DateTimeOffset.UtcNow);
        var n3 = new Notification(user2, null, NotificationType.TicketRejected, "Rej 1", "Msg 3", null, DateTimeOffset.UtcNow);

        context.Notifications.AddRange(n1, n2, n3);
        await context.SaveChangesAsync();

        var service = new NotificationService(context);

        // Act - all notifications for user1
        var allUser1 = await service.GetMyNotificationsAsync(user1.ToString(), 1, 10, unreadOnly: false);
        // Act - unread only for user1
        var unreadUser1 = await service.GetMyNotificationsAsync(user1.ToString(), 1, 10, unreadOnly: true);

        // Assert
        Assert.Equal(2, allUser1.TotalCount);
        Assert.Single(unreadUser1.Items);
        Assert.Equal(n1.Id, unreadUser1.Items[0].Id);
    }

    [Fact]
    public async Task MarkAsReadAsync_ValidId_MarksNotificationRead()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var user = Guid.NewGuid();
        var n = new Notification(user, null, NotificationType.WorkStarted, "Started", "Msg", null, DateTimeOffset.UtcNow);
        context.Notifications.Add(n);
        await context.SaveChangesAsync();

        var service = new NotificationService(context);

        // Act
        await service.MarkAsReadAsync(n.Id, user.ToString());

        // Assert
        var updated = await context.Notifications.FindAsync(n.Id);
        Assert.NotNull(updated);
        Assert.True(updated.IsRead);
        Assert.NotNull(updated.ReadAtUtc);
    }

    [Fact]
    public async Task MarkAsReadAsync_WrongUser_ThrowsKeyNotFoundException()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var owner = Guid.NewGuid();
        var impostor = Guid.NewGuid();
        var n = new Notification(owner, null, NotificationType.WorkStarted, "Started", "Msg", null, DateTimeOffset.UtcNow);
        context.Notifications.Add(n);
        await context.SaveChangesAsync();

        var service = new NotificationService(context);

        // Act & Assert
        await Assert.ThrowsAsync<KeyNotFoundException>(() =>
            service.MarkAsReadAsync(n.Id, impostor.ToString()));
    }

    [Fact]
    public async Task MarkAllAsReadAsync_MarksAllUnreadForUser()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var user = Guid.NewGuid();
        var n1 = new Notification(user, null, NotificationType.TicketSubmitted, "T1", "Msg", null, DateTimeOffset.UtcNow);
        var n2 = new Notification(user, null, NotificationType.WorkStarted, "T2", "Msg", null, DateTimeOffset.UtcNow);
        context.Notifications.AddRange(n1, n2);
        await context.SaveChangesAsync();

        var service = new NotificationService(context);

        // Act
        await service.MarkAllAsReadAsync(user.ToString());

        // Assert
        var unreadCount = await context.Notifications.CountAsync(n => n.UserId == user && !n.IsRead);
        Assert.Equal(0, unreadCount);
    }

    [Fact]
    public async Task GetPreferencesAsync_ReturnsDefaultsWhenNoneSaved()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var user = Guid.NewGuid();
        var service = new NotificationService(context);

        // Act
        var prefs = await service.GetPreferencesAsync(user.ToString());

        // Assert
        Assert.NotEmpty(prefs);
        Assert.All(prefs, p => Assert.True(p.IsEnabled));
    }

    [Fact]
    public async Task UpdatePreferencesAsync_PersistsNewSettings()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var user = Guid.NewGuid();
        var service = new NotificationService(context);

        var request = new UpdateNotificationPreferencesRequest(
        [
            new NotificationPreferenceItem(NotificationChannel.Email, NotificationType.TicketSubmitted, false),
            new NotificationPreferenceItem(NotificationChannel.InApp, NotificationType.TicketSubmitted, true)
        ]);

        // Act
        await service.UpdatePreferencesAsync(user.ToString(), request);

        // Assert
        var saved = await context.NotificationPreferences
            .FirstOrDefaultAsync(p => p.UserId == user && p.Channel == NotificationChannel.Email && p.Type == NotificationType.TicketSubmitted);
        Assert.NotNull(saved);
        Assert.False(saved.IsEnabled);
    }
}
