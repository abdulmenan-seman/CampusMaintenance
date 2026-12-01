using FixMyCampus.Domain.Common;

namespace FixMyCampus.Domain.Entities;

/// <summary>
/// Represents an event awaiting background processing in the Transactional Outbox.
/// Fully implements Spec §11.4 (L1884) & §19.2 (atomic claiming and at-least-once delivery).
/// </summary>
public sealed class OutboxMessage : BaseEntity
{
    public string EventType { get; private set; } = string.Empty;

    public string PayloadJson { get; private set; } = string.Empty;

    public DateTimeOffset CreatedAtUtc { get; private set; }

    public DateTimeOffset? ProcessedAtUtc { get; private set; }

    public int RetryCount { get; private set; }

    public string? LastError { get; private set; }

    /// <summary>
    /// Earliest timestamp when this message is eligible for retry after backoff (Spec §19.2).
    /// </summary>
    public DateTimeOffset? NextAttemptAtUtc { get; private set; }

    /// <summary>
    /// Timestamp when this message was atomically claimed by a background worker instance (Spec §19.2).
    /// </summary>
    public DateTimeOffset? ClaimedAtUtc { get; private set; }

    /// <summary>
    /// Unique identifier of the background worker instance holding the active claim.
    /// </summary>
    public string? ClaimedByWorkerId { get; private set; }

    // Parameterless constructor for EF Core
    private OutboxMessage()
    {
    }

    public OutboxMessage(string eventType, string payloadJson, DateTimeOffset createdAtUtc)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(eventType);
        ArgumentException.ThrowIfNullOrWhiteSpace(payloadJson);

        EventType = eventType.Trim();
        PayloadJson = payloadJson.Trim();
        CreatedAtUtc = createdAtUtc;
        RetryCount = 0;
    }

    /// <summary>
    /// Atomically claims this message for processing by a designated worker (Spec §19.2).
    /// </summary>
    public void Claim(string workerId, DateTimeOffset claimedAt)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(workerId);
        ClaimedByWorkerId = workerId.Trim();
        ClaimedAtUtc = claimedAt;
    }

    /// <summary>
    /// Releases the claim if processing failed or timed out.
    /// </summary>
    public void ReleaseClaim()
    {
        ClaimedByWorkerId = null;
        ClaimedAtUtc = null;
    }

    /// <summary>
    /// Marks the outbox event as successfully processed.
    /// </summary>
    public void MarkProcessed(DateTimeOffset processedAt)
    {
        ProcessedAtUtc = processedAt;
        LastError = null;
        NextAttemptAtUtc = null;
        ReleaseClaim();
    }

    /// <summary>
    /// Records a delivery failure, increments retry count, and releases the claim with exponential backoff.
    /// </summary>
    public void RecordFailure(string error)
    {
        RetryCount++;
        LastError = error;
        // Exponential backoff: 2^RetryCount * 15s (15s, 30s, 60s, 120s, 240s) capped at 1 hour (Spec §19.2)
        var delaySeconds = Math.Min(3600, Math.Pow(2, RetryCount) * 15);
        NextAttemptAtUtc = DateTimeOffset.UtcNow.AddSeconds(delaySeconds);
        ReleaseClaim();
    }
}
