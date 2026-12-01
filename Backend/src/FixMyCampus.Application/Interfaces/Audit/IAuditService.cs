namespace FixMyCampus.Application.Interfaces.Audit;

public interface IAuditService
{
    Task RecordAuditEventAsync(
        Guid? actorUserId,
        string eventType,
        string? resourceType = null,
        Guid? resourceId = null,
        string? details = null,
        string? ipAddress = null,
        CancellationToken ct = default);
}
