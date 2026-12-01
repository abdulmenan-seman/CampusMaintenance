namespace FixMyCampus.Application.Interfaces.Notifications;

public interface IRealTimeNotificationPublisher
{
    Task PublishNotificationAsync(Guid userId, object notification, CancellationToken ct = default);
}
