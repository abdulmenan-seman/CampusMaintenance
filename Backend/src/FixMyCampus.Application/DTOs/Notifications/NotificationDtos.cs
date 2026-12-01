using FixMyCampus.Domain.Enums;

namespace FixMyCampus.Application.DTOs.Notifications;

public record NotificationDto(
    Guid Id,
    Guid UserId,
    Guid? TicketId,
    NotificationType Type,
    string Title,
    string Message,
    string? TargetUrl,
    bool IsRead,
    DateTimeOffset? ReadAtUtc,
    DateTimeOffset CreatedAtUtc);

public record NotificationPreferenceDto(
    NotificationChannel Channel,
    NotificationType Type,
    bool IsEnabled);

public record UpdateNotificationPreferencesRequest(
    IReadOnlyList<NotificationPreferenceItem> Preferences);

public record NotificationPreferenceItem(
    NotificationChannel Channel,
    NotificationType Type,
    bool IsEnabled);
