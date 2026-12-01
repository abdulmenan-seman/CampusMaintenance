using FixMyCampus.Domain.Common;

namespace FixMyCampus.Domain.Entities;

/// <summary>
/// Stores security and administrative audit events (Spec §11.4 L1888, §17.2 & §8.5).
/// </summary>
public sealed class AuditEvent : BaseEntity
{
    public Guid? ActorUserId { get; private set; }

    public string EventType { get; private set; } = string.Empty;

    public string? ResourceType { get; private set; }

    public Guid? ResourceId { get; private set; }

    public string? Details { get; private set; }

    public string? IpAddress { get; private set; }

    public DateTimeOffset OccurredAtUtc { get; private set; }

    // Parameterless constructor for EF Core
    private AuditEvent()
    {
    }

    public AuditEvent(
        Guid? actorUserId,
        string eventType,
        string? resourceType,
        Guid? resourceId,
        string? details,
        string? ipAddress,
        DateTimeOffset occurredAtUtc)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(eventType);

        ActorUserId = actorUserId;
        EventType = eventType.Trim();
        ResourceType = resourceType?.Trim();
        ResourceId = resourceId;
        Details = details?.Trim();
        IpAddress = ipAddress?.Trim();
        OccurredAtUtc = occurredAtUtc;
    }
}
