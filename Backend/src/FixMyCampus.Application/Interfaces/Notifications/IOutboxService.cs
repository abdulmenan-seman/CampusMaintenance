namespace FixMyCampus.Application.Interfaces.Notifications;

/// <summary>
/// Service to enqueue events into the Transactional Outbox (Spec §19.2).
/// </summary>
public interface IOutboxService
{
    Task EnqueueEventAsync<T>(
        string eventType,
        T eventPayload,
        CancellationToken ct = default);
}
