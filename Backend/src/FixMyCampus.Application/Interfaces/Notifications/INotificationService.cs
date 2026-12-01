using FixMyCampus.Application.DTOs.Common;
using FixMyCampus.Application.DTOs.Notifications;

namespace FixMyCampus.Application.Interfaces.Notifications;

public interface INotificationService
{
    Task<PaginatedResponse<NotificationDto>> GetMyNotificationsAsync(
        string userId,
        int page = 1,
        int pageSize = 20,
        bool? unreadOnly = null,
        CancellationToken ct = default);

    Task MarkAsReadAsync(Guid id, string userId, CancellationToken ct = default);

    Task MarkAllAsReadAsync(string userId, CancellationToken ct = default);

    Task<IReadOnlyList<NotificationPreferenceDto>> GetPreferencesAsync(string userId, CancellationToken ct = default);

    Task UpdatePreferencesAsync(string userId, UpdateNotificationPreferencesRequest request, CancellationToken ct = default);
}
