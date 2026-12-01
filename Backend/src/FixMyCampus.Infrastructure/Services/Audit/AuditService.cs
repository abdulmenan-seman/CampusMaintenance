using FixMyCampus.Application.Interfaces.Audit;
using FixMyCampus.Domain.Entities;
using FixMyCampus.Infrastructure.Persistence;

namespace FixMyCampus.Infrastructure.Services.Audit;

public class AuditService(ApplicationDbContext context) : IAuditService
{
    public async Task RecordAuditEventAsync(
        Guid? actorUserId,
        string eventType,
        string? resourceType = null,
        Guid? resourceId = null,
        string? details = null,
        string? ipAddress = null,
        CancellationToken ct = default)
    {
        var audit = new AuditEvent(
            actorUserId,
            eventType,
            resourceType,
            resourceId,
            details,
            ipAddress,
            DateTimeOffset.UtcNow);

        context.AuditEvents.Add(audit);
        await context.SaveChangesAsync(ct);
    }
}
