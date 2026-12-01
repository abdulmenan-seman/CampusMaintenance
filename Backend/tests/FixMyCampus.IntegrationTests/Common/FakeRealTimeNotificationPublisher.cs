using FixMyCampus.Application.Interfaces.Notifications;

namespace FixMyCampus.IntegrationTests.Common;

public sealed class FakeRealTimeNotificationPublisher : IRealTimeNotificationPublisher
{
    public List<(Guid UserId, object Notification)> PublishedNotifications { get; } = new();

    public Task PublishNotificationAsync(Guid userId, object notification, CancellationToken ct = default)
    {
        PublishedNotifications.Add((userId, notification));
        return Task.CompletedTask;
    }
}
