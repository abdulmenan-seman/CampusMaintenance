using System.Text.Json;
using FixMyCampus.Application.Interfaces.Notifications;
using FixMyCampus.Domain.Entities;
using FixMyCampus.Infrastructure.Persistence;

namespace FixMyCampus.Infrastructure.Services.Notifications;

public class OutboxService(ApplicationDbContext context) : IOutboxService
{
    public async Task EnqueueEventAsync<T>(string eventType, T eventPayload, CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(eventType);
        ArgumentNullException.ThrowIfNull(eventPayload);

        var json = JsonSerializer.Serialize(eventPayload, new JsonSerializerOptions
        {
            WriteIndented = false
        });

        var message = new OutboxMessage(eventType, json, DateTimeOffset.UtcNow);
        context.OutboxMessages.Add(message);
        await context.SaveChangesAsync(ct);
    }
}
