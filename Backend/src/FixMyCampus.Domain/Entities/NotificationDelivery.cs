using FixMyCampus.Domain.Common;
using FixMyCampus.Domain.Enums;

namespace FixMyCampus.Domain.Entities;

/// <summary>
/// Records delivery attempts and status across notification channels (Spec §6.4 & §11.4 L1880).
/// </summary>
public sealed class NotificationDelivery : BaseEntity
{
    public Guid NotificationId { get; private set; }

    public NotificationChannel Channel { get; private set; }

    public DeliveryStatus Status { get; private set; }

    public int AttemptCount { get; private set; }

    public string? ErrorMessage { get; private set; }

    public DateTimeOffset? SentAtUtc { get; private set; }

    // Parameterless constructor for EF Core
    private NotificationDelivery()
    {
    }

    public NotificationDelivery(Guid notificationId, NotificationChannel channel)
    {
        if (notificationId == Guid.Empty)
            throw new ArgumentException("NotificationId cannot be empty.", nameof(notificationId));

        NotificationId = notificationId;
        Channel = channel;
        Status = DeliveryStatus.Pending;
        AttemptCount = 0;
    }

    /// <summary>
    /// Records successful delivery.
    /// </summary>
    public void MarkSent(DateTimeOffset sentAt)
    {
        AttemptCount++;
        Status = DeliveryStatus.Sent;
        SentAtUtc = sentAt;
        ErrorMessage = null;
    }

    /// <summary>
    /// Records a delivery failure.
    /// </summary>
    public void RecordFailure(string error)
    {
        AttemptCount++;
        Status = DeliveryStatus.Failed;
        ErrorMessage = error;
    }
}
