using FixMyCampus.Api.Hubs;
using FixMyCampus.Application.Interfaces.Notifications;
using Microsoft.AspNetCore.SignalR;

namespace FixMyCampus.Api.Services;

public class RealTimeNotificationPublisher(
    IHubContext<NotificationHub> hubContext,
    ILogger<RealTimeNotificationPublisher> logger) : IRealTimeNotificationPublisher
{
    public async Task PublishNotificationAsync(Guid userId, object notification, CancellationToken ct = default)
    {
        try
        {
            await hubContext.Clients.User(userId.ToString())
                .SendAsync("NotificationReceived", notification, ct);
            logger.LogDebug("Real-time notification pushed via SignalR to user {UserId}", userId);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Failed to push real-time notification to user {UserId}", userId);
        }
    }
}
