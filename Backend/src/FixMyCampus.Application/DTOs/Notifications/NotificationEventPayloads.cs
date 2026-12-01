using FixMyCampus.Domain.Enums;

namespace FixMyCampus.Application.DTOs.Notifications;

public record TicketNotificationPayload(
    Guid TicketId,
    string TicketNumber,
    string Title,
    string Status,
    string Priority,
    Guid RecipientUserId,
    string RecipientEmail,
    string RecipientName,
    string Message,
    NotificationType NotificationType,
    string? TargetUrl = null);

public record UserWelcomeNotificationPayload(
    Guid UserId,
    string Email,
    string FirstName,
    string LastName,
    string UniversityId,
    string Role,
    string TemporaryPassword,
    string? LoginUrl = null);
