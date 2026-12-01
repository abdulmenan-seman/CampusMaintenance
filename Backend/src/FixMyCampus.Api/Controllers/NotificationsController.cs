using System.Security.Claims;
using FixMyCampus.Application.DTOs.Common;
using FixMyCampus.Application.DTOs.Notifications;
using FixMyCampus.Application.Interfaces.Notifications;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FixMyCampus.Api.Controllers;

[ApiController]
[Route("api/notifications")]
[Authorize(Policy = "RequireAuthenticated")]
public class NotificationsController(INotificationService notificationService) : ControllerBase
{
    private string CurrentUserId =>
        User.FindFirstValue("sub")
        ?? User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? string.Empty;

    /// <summary>
    /// Gets paginated notifications for the current authenticated user (§13.11).
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(PaginatedResponse<NotificationDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetNotifications(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] bool? unreadOnly = null,
        CancellationToken ct = default)
    {
        var result = await notificationService.GetMyNotificationsAsync(CurrentUserId, page, pageSize, unreadOnly, ct);
        return Ok(result);
    }

    /// <summary>
    /// Marks a specific notification as read (§13.11).
    /// </summary>
    [HttpPatch("{id:guid}/read")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> MarkAsRead([FromRoute] Guid id, CancellationToken ct)
    {
        await notificationService.MarkAsReadAsync(id, CurrentUserId, ct);
        return NoContent();
    }

    /// <summary>
    /// Marks all unread notifications as read for the current user (§13.11).
    /// </summary>
    [HttpPatch("read-all")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> MarkAllAsRead(CancellationToken ct)
    {
        await notificationService.MarkAllAsReadAsync(CurrentUserId, ct);
        return NoContent();
    }

    /// <summary>
    /// Gets notification channel preferences for the current user (§13.11).
    /// </summary>
    [HttpGet("preferences")]
    [ProducesResponseType(typeof(IReadOnlyList<NotificationPreferenceDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetPreferences(CancellationToken ct)
    {
        var result = await notificationService.GetPreferencesAsync(CurrentUserId, ct);
        return Ok(result);
    }

    /// <summary>
    /// Updates notification channel preferences for the current user (§13.11).
    /// </summary>
    [HttpPut("preferences")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> UpdatePreferences([FromBody] UpdateNotificationPreferencesRequest request, CancellationToken ct)
    {
        await notificationService.UpdatePreferencesAsync(CurrentUserId, request, ct);
        return NoContent();
    }
}
