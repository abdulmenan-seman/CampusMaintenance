using FixMyCampus.Domain.Common;
using FixMyCampus.Domain.Enums;

namespace FixMyCampus.Domain.Entities;

/// <summary>
/// User notification preference configuration per channel and event type (Spec §6.4).
/// </summary>
public sealed class NotificationPreference : BaseEntity
{
    public Guid UserId { get; private set; }

    public NotificationChannel Channel { get; private set; }

    public NotificationType Type { get; private set; }

    public bool IsEnabled { get; private set; }

    // Parameterless constructor for EF Core
    private NotificationPreference()
    {
    }

    public NotificationPreference(Guid userId, NotificationChannel channel, NotificationType type, bool isEnabled = true)
    {
        if (userId == Guid.Empty)
            throw new ArgumentException("UserId cannot be empty.", nameof(userId));

        UserId = userId;
        Channel = channel;
        Type = type;
        IsEnabled = isEnabled;
    }

    public void SetEnabled(bool isEnabled)
    {
        IsEnabled = isEnabled;
    }
}
