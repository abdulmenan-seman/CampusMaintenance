using FixMyCampus.Domain.Entities;
using FixMyCampus.Domain.Enums;
using Xunit;

namespace FixMyCampus.Domain.Tests.Entities;

public class Phase6DomainEntityTests
{
    // -------------------------------------------------------------------------
    // OutboxMessage Tests (Spec §11.4 & §19.2)
    // -------------------------------------------------------------------------
    [Fact]
    public void OutboxMessage_Constructor_SetsInitialState()
    {
        var now = DateTimeOffset.UtcNow;
        var msg = new OutboxMessage("TicketApproved", "{\"ticketId\":\"123\"}", now);

        Assert.NotEqual(Guid.Empty, msg.Id);
        Assert.Equal("TicketApproved", msg.EventType);
        Assert.Equal("{\"ticketId\":\"123\"}", msg.PayloadJson);
        Assert.Equal(now, msg.CreatedAtUtc);
        Assert.Null(msg.ProcessedAtUtc);
        Assert.Equal(0, msg.RetryCount);
        Assert.Null(msg.LastError);
        Assert.Null(msg.ClaimedAtUtc);
        Assert.Null(msg.ClaimedByWorkerId);
    }

    [Theory]
    [InlineData("", "payload")]
    [InlineData("   ", "payload")]
    [InlineData("event", "")]
    [InlineData("event", "   ")]
    public void OutboxMessage_Constructor_ThrowsOnInvalidInput(string eventType, string payload)
    {
        Assert.Throws<ArgumentException>(() => new OutboxMessage(eventType, payload, DateTimeOffset.UtcNow));
    }

    [Fact]
    public void OutboxMessage_Claim_SetsClaimProperties()
    {
        var msg = new OutboxMessage("TicketApproved", "{}", DateTimeOffset.UtcNow);
        var now = DateTimeOffset.UtcNow;

        msg.Claim("worker-node-1", now);

        Assert.Equal("worker-node-1", msg.ClaimedByWorkerId);
        Assert.Equal(now, msg.ClaimedAtUtc);
    }

    [Fact]
    public void OutboxMessage_ReleaseClaim_ClearsClaimProperties()
    {
        var msg = new OutboxMessage("TicketApproved", "{}", DateTimeOffset.UtcNow);
        msg.Claim("worker-node-1", DateTimeOffset.UtcNow);

        msg.ReleaseClaim();

        Assert.Null(msg.ClaimedByWorkerId);
        Assert.Null(msg.ClaimedAtUtc);
    }

    [Fact]
    public void OutboxMessage_MarkProcessed_ClearsClaimAndSetsProcessedTime()
    {
        var msg = new OutboxMessage("TicketApproved", "{}", DateTimeOffset.UtcNow);
        msg.Claim("worker-node-1", DateTimeOffset.UtcNow);

        var processedAt = DateTimeOffset.UtcNow;
        msg.MarkProcessed(processedAt);

        Assert.Equal(processedAt, msg.ProcessedAtUtc);
        Assert.Null(msg.LastError);
        Assert.Null(msg.ClaimedByWorkerId);
        Assert.Null(msg.ClaimedAtUtc);
    }

    [Fact]
    public void OutboxMessage_RecordFailure_IncrementsRetryAndSetsError()
    {
        var msg = new OutboxMessage("TicketApproved", "{}", DateTimeOffset.UtcNow);
        msg.Claim("worker-node-1", DateTimeOffset.UtcNow);

        msg.RecordFailure("SMTP connection timed out");

        Assert.Equal(1, msg.RetryCount);
        Assert.Equal("SMTP connection timed out", msg.LastError);
        Assert.Null(msg.ClaimedByWorkerId);
        Assert.Null(msg.ClaimedAtUtc);
    }

    // -------------------------------------------------------------------------
    // Notification Tests (Spec §11.4 L1876)
    // -------------------------------------------------------------------------
    [Fact]
    public void Notification_Constructor_SetsInitialState()
    {
        var userId = Guid.NewGuid();
        var ticketId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;

        var notif = new Notification(userId, ticketId, NotificationType.TicketApproved, "Approved", "Your ticket has been approved", "/tickets/123", now);

        Assert.NotEqual(Guid.Empty, notif.Id);
        Assert.Equal(userId, notif.UserId);
        Assert.Equal(ticketId, notif.TicketId);
        Assert.Equal(NotificationType.TicketApproved, notif.Type);
        Assert.Equal("Approved", notif.Title);
        Assert.Equal("Your ticket has been approved", notif.Message);
        Assert.Equal("/tickets/123", notif.TargetUrl);
        Assert.False(notif.IsRead);
        Assert.Null(notif.ReadAtUtc);
        Assert.Equal(now, notif.CreatedAtUtc);
    }

    [Fact]
    public void Notification_MarkAsRead_SetsReadPropertiesOnce()
    {
        var notif = new Notification(Guid.NewGuid(), null, NotificationType.SlaWarning, "Warning", "SLA threshold reached", null, DateTimeOffset.UtcNow);
        var readAt = DateTimeOffset.UtcNow;

        notif.MarkAsRead(readAt);

        Assert.True(notif.IsRead);
        Assert.Equal(readAt, notif.ReadAtUtc);

        // Calling again should be idempotent
        var later = readAt.AddHours(1);
        notif.MarkAsRead(later);
        Assert.Equal(readAt, notif.ReadAtUtc);
    }

    [Fact]
    public void Notification_Constructor_ThrowsOnEmptyUserOrEmptyTitle()
    {
        Assert.Throws<ArgumentException>(() => new Notification(Guid.Empty, null, NotificationType.TicketSubmitted, "Title", "Message", null, DateTimeOffset.UtcNow));
        Assert.Throws<ArgumentException>(() => new Notification(Guid.NewGuid(), null, NotificationType.TicketSubmitted, "", "Message", null, DateTimeOffset.UtcNow));
    }

    // -------------------------------------------------------------------------
    // NotificationDelivery Tests (Spec §11.4 L1880)
    // -------------------------------------------------------------------------
    [Fact]
    public void NotificationDelivery_MarkSent_UpdatesStatus()
    {
        var delivery = new NotificationDelivery(Guid.NewGuid(), NotificationChannel.Email);
        Assert.Equal(DeliveryStatus.Pending, delivery.Status);
        Assert.Equal(0, delivery.AttemptCount);

        var sentAt = DateTimeOffset.UtcNow;
        delivery.MarkSent(sentAt);

        Assert.Equal(DeliveryStatus.Sent, delivery.Status);
        Assert.Equal(1, delivery.AttemptCount);
        Assert.Equal(sentAt, delivery.SentAtUtc);
        Assert.Null(delivery.ErrorMessage);
    }

    [Fact]
    public void NotificationDelivery_RecordFailure_UpdatesFailureState()
    {
        var delivery = new NotificationDelivery(Guid.NewGuid(), NotificationChannel.Push);
        delivery.RecordFailure("FCM token unregistered");

        Assert.Equal(DeliveryStatus.Failed, delivery.Status);
        Assert.Equal(1, delivery.AttemptCount);
        Assert.Equal("FCM token unregistered", delivery.ErrorMessage);
        Assert.Null(delivery.SentAtUtc);
    }

    // -------------------------------------------------------------------------
    // NotificationPreference Tests (Spec §6.4)
    // -------------------------------------------------------------------------
    [Fact]
    public void NotificationPreference_SetEnabled_UpdatesPreference()
    {
        var pref = new NotificationPreference(Guid.NewGuid(), NotificationChannel.Email, NotificationType.WorkStarted, true);
        Assert.True(pref.IsEnabled);

        pref.SetEnabled(false);
        Assert.False(pref.IsEnabled);
    }

    // -------------------------------------------------------------------------
    // SlaPolicy Tests (Spec §7.2 & §11.4 L1872)
    // -------------------------------------------------------------------------
    [Fact]
    public void SlaPolicy_Constructor_SetsProperties()
    {
        var policy = new SlaPolicy("Critical Campus SLA", TicketPriority.Critical, 2, 8, 75);

        Assert.NotEqual(Guid.Empty, policy.Id);
        Assert.Equal("Critical Campus SLA", policy.Name);
        Assert.Equal(TicketPriority.Critical, policy.Priority);
        Assert.Equal(2, policy.ResponseTargetHours);
        Assert.Equal(8, policy.ResolutionTargetHours);
        Assert.Equal(75, policy.WarningThresholdPercentage);
        Assert.True(policy.IsActive);
    }

    [Fact]
    public void SlaPolicy_Update_ModifiesTargets()
    {
        var policy = new SlaPolicy("High Priority Default", TicketPriority.High, 4, 24, 80);
        policy.Update("High Priority Revised", 3, 20, 85);

        Assert.Equal("High Priority Revised", policy.Name);
        Assert.Equal(3, policy.ResponseTargetHours);
        Assert.Equal(20, policy.ResolutionTargetHours);
        Assert.Equal(85, policy.WarningThresholdPercentage);
    }

    [Theory]
    [InlineData(0, 10, 75)]
    [InlineData(5, 0, 75)]
    [InlineData(5, 10, 0)]
    [InlineData(5, 10, 101)]
    public void SlaPolicy_Constructor_ValidatesBounds(int responseHours, int resolutionHours, int warningPct)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new SlaPolicy("Invalid", TicketPriority.Medium, responseHours, resolutionHours, warningPct));
    }

    [Fact]
    public void SlaPolicy_ActivateDeactivate_TogglesState()
    {
        var policy = new SlaPolicy("General SLA", TicketPriority.Low, 24, 72);
        Assert.True(policy.IsActive);

        policy.Deactivate();
        Assert.False(policy.IsActive);

        policy.Activate();
        Assert.True(policy.IsActive);
    }

    // -------------------------------------------------------------------------
    // AuditEvent Tests (Spec §11.4 L1888 & §8.5)
    // -------------------------------------------------------------------------
    [Fact]
    public void AuditEvent_Constructor_SetsProperties()
    {
        var actorId = Guid.NewGuid();
        var resourceId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;

        var audit = new AuditEvent(actorId, "RoleAssigned", "User", resourceId, "Assigned CampusAdmin role", "192.168.1.100", now);

        Assert.NotEqual(Guid.Empty, audit.Id);
        Assert.Equal(actorId, audit.ActorUserId);
        Assert.Equal("RoleAssigned", audit.EventType);
        Assert.Equal("User", audit.ResourceType);
        Assert.Equal(resourceId, audit.ResourceId);
        Assert.Equal("Assigned CampusAdmin role", audit.Details);
        Assert.Equal("192.168.1.100", audit.IpAddress);
        Assert.Equal(now, audit.OccurredAtUtc);
    }
}
