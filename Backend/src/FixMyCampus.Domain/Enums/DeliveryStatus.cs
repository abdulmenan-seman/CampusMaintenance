namespace FixMyCampus.Domain.Enums;

/// <summary>
/// Delivery status for a notification channel attempt (Spec §6.4).
/// </summary>
public enum DeliveryStatus
{
    Pending = 1,
    Sent = 2,
    Failed = 3
}
