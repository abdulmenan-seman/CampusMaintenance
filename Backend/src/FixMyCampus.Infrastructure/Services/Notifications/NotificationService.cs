using FixMyCampus.Application.DTOs.Common;
using FixMyCampus.Application.DTOs.Notifications;
using FixMyCampus.Application.Interfaces.Notifications;
using FixMyCampus.Domain.Entities;
using FixMyCampus.Domain.Enums;
using FixMyCampus.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FixMyCampus.Infrastructure.Services.Notifications;

public class NotificationService(ApplicationDbContext context) : INotificationService
{
    public async Task<PaginatedResponse<NotificationDto>> GetMyNotificationsAsync(
        string userId,
        int page = 1,
        int pageSize = 20,
        bool? unreadOnly = null,
        CancellationToken ct = default)
    {
        if (!Guid.TryParse(userId, out var userGuid))
            throw new ArgumentException("Invalid user ID.", nameof(userId));

        var query = context.Notifications.AsNoTracking().Where(n => n.UserId == userGuid);

        if (unreadOnly == true)
        {
            query = query.Where(n => !n.IsRead);
        }

        var total = await query.CountAsync(ct);

        var items = await query
            .OrderByDescending(n => n.CreatedAtUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(n => new NotificationDto(
                n.Id,
                n.UserId,
                n.TicketId,
                n.Type,
                n.Title,
                n.Message,
                n.TargetUrl,
                n.IsRead,
                n.ReadAtUtc,
                n.CreatedAtUtc))
            .ToListAsync(ct);

        return new PaginatedResponse<NotificationDto>(items, total, page, pageSize);
    }

    public async Task MarkAsReadAsync(Guid id, string userId, CancellationToken ct = default)
    {
        if (!Guid.TryParse(userId, out var userGuid))
            throw new ArgumentException("Invalid user ID.", nameof(userId));

        var notif = await context.Notifications.FirstOrDefaultAsync(n => n.Id == id && n.UserId == userGuid, ct)
            ?? throw new KeyNotFoundException($"Notification '{id}' was not found.");

        notif.MarkAsRead(DateTimeOffset.UtcNow);
        await context.SaveChangesAsync(ct);
    }

    public async Task MarkAllAsReadAsync(string userId, CancellationToken ct = default)
    {
        if (!Guid.TryParse(userId, out var userGuid))
            throw new ArgumentException("Invalid user ID.", nameof(userId));

        var unread = await context.Notifications
            .Where(n => n.UserId == userGuid && !n.IsRead)
            .ToListAsync(ct);

        var now = DateTimeOffset.UtcNow;
        foreach (var notif in unread)
        {
            notif.MarkAsRead(now);
        }

        await context.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<NotificationPreferenceDto>> GetPreferencesAsync(string userId, CancellationToken ct = default)
    {
        if (!Guid.TryParse(userId, out var userGuid))
            throw new ArgumentException("Invalid user ID.", nameof(userId));

        var prefs = await context.NotificationPreferences.AsNoTracking()
            .Where(p => p.UserId == userGuid)
            .Select(p => new NotificationPreferenceDto(p.Channel, p.Type, p.IsEnabled))
            .ToListAsync(ct);

        if (prefs.Count == 0)
        {
            var defaults = new List<NotificationPreferenceDto>();
            foreach (NotificationType type in Enum.GetValues<NotificationType>())
            {
                defaults.Add(new NotificationPreferenceDto(NotificationChannel.InApp, type, true));
                defaults.Add(new NotificationPreferenceDto(NotificationChannel.Email, type, true));
            }
            return defaults;
        }

        return prefs;
    }

    public async Task UpdatePreferencesAsync(string userId, UpdateNotificationPreferencesRequest request, CancellationToken ct = default)
    {
        if (!Guid.TryParse(userId, out var userGuid))
            throw new ArgumentException("Invalid user ID.", nameof(userId));

        ArgumentNullException.ThrowIfNull(request);

        var existing = await context.NotificationPreferences
            .Where(p => p.UserId == userGuid)
            .ToListAsync(ct);

        foreach (var item in request.Preferences)
        {
            var match = existing.FirstOrDefault(p => p.Channel == item.Channel && p.Type == item.Type);
            if (match is not null)
            {
                match.SetEnabled(item.IsEnabled);
            }
            else
            {
                context.NotificationPreferences.Add(new NotificationPreference(userGuid, item.Channel, item.Type, item.IsEnabled));
            }
        }

        await context.SaveChangesAsync(ct);
    }
}
