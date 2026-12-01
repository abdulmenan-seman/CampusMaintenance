using FixMyCampus.Domain.Common;
using FixMyCampus.Domain.Enums;

namespace FixMyCampus.Domain.Entities;

/// <summary>
/// Represents an in-app user notification (Spec §6 & §11.4 L1876).
/// </summary>
public sealed class Notification : BaseEntity
{
    public Guid UserId { get; private set; }

    public Guid? TicketId { get; private set; }

    public NotificationType Type { get; private set; }

    public string Title { get; private set; } = string.Empty;

    public string Message { get; private set; } = string.Empty;

    public string? TargetUrl { get; private set; }

    public bool IsRead { get; private set; }

    public DateTimeOffset? ReadAtUtc { get; private set; }

    public DateTimeOffset CreatedAtUtc { get; private set; }

    // Parameterless constructor for EF Core
    private Notification()
    {
    }

    public Notification(
        Guid userId,
        Guid? ticketId,
        NotificationType type,
        string title,
        string message,
        string? targetUrl,
        DateTimeOffset createdAtUtc)
    {
        if (userId == Guid.Empty)
            throw new ArgumentException("UserId cannot be empty.", nameof(userId));

        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        ArgumentException.ThrowIfNullOrWhiteSpace(message);

        UserId = userId;
        TicketId = ticketId;
        Type = type;
        Title = title.Trim();
        Message = message.Trim();
        TargetUrl = targetUrl?.Trim();
        CreatedAtUtc = createdAtUtc;
        IsRead = false;
    }

    /// <summary>
    /// Marks the notification as read.
    /// </summary>
    public void MarkAsRead(DateTimeOffset readAt)
    {
        if (IsRead)
            return;

        IsRead = true;
        ReadAtUtc = readAt;
    }
}
