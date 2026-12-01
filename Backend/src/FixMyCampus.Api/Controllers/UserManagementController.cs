using System.Security.Claims;
using FixMyCampus.Application.DTOs.Auth;
using FixMyCampus.Application.DTOs.Common;
using FixMyCampus.Application.Interfaces.Auth;
using FixMyCampus.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FixMyCampus.Api.Controllers;

[ApiController]
[Route("api/users")]
[Authorize(Policy = "CanManageUsers")]
public class UserManagementController(IUserManagementService userManagementService)
    : ControllerBase
{
    // After Stage 4, all JWTs use "sub" directly (claim map cleared).
    // Keep the fallback for the transition period.
    private string CurrentUserId =>
        User.FindFirstValue("sub")
        ?? User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? string.Empty;

    // POST /api/users
    [HttpPost]
    [ProducesResponseType(typeof(UserInfoDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> CreateUser(
        [FromBody] CreateUserRequest request,
        CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return ValidationProblem(ModelState);

        try
        {
            var result = await userManagementService.CreateUserAsync(request, CurrentUserId, ct);
            return CreatedAtAction(
                nameof(GetUserById),
                new { id = result.Id },
                result);
        }
        catch (UnauthorizedAccessException ex)
        {
            return Problem(
                detail:     ex.Message,
                statusCode: StatusCodes.Status403Forbidden,
                title:      "Forbidden");
        }
        catch (InvalidOperationException ex)
        {
            return Problem(
                detail:     ex.Message,
                statusCode: StatusCodes.Status400BadRequest,
                title:      "User Creation Failed");
        }
        catch (ArgumentException ex)
        {
            return Problem(
                detail:     ex.Message,
                statusCode: StatusCodes.Status400BadRequest,
                title:      "Invalid Request");
        }
    }

    // GET /api/users
    [HttpGet]
    [ProducesResponseType(typeof(PaginatedResponse<UserInfoDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetUsers(
        [FromQuery] int page     = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct     = default)
    {
        var (items, total) = await userManagementService.GetUsersAsync(page, pageSize, ct);

        return Ok(new PaginatedResponse<UserInfoDto>(
            Items:      items,
            TotalCount: total,
            Page:       page,
            PageSize:   pageSize));
    }

    // GET /api/users/{id}
    [HttpGet("{id}")]
    [ProducesResponseType(typeof(UserInfoDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetUserById(string id, CancellationToken ct)
    {
        try
        {
            var result = await userManagementService.GetUserByIdAsync(id, ct);
            return Ok(result);
        }
        catch (KeyNotFoundException ex)
        {
            return Problem(
                detail:     ex.Message,
                statusCode: StatusCodes.Status404NotFound,
                title:      "Not Found");
        }
    }

    // PATCH /api/users/{id}/status
    [HttpPatch("{id}/status")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateStatus(
        string                      id,
        [FromBody] UpdateStatusRequest request,
        CancellationToken ct)
    {
        if (!Enum.TryParse<AccountStatus>(request.Status, ignoreCase: true, out var status))
        {
            return Problem(
                detail:     $"'{request.Status}' is not a valid AccountStatus. Valid values: Active, Suspended, Deactivated.",
                statusCode: StatusCodes.Status400BadRequest,
                title:      "Invalid Status");
        }

        try
        {
            await userManagementService.UpdateStatusAsync(id, status, ct);
            return NoContent();
        }
        catch (KeyNotFoundException ex)
        {
            return Problem(
                detail:     ex.Message,
                statusCode: StatusCodes.Status404NotFound,
                title:      "Not Found");
        }
        catch (InvalidOperationException ex)
        {
            return Problem(
                detail:     ex.Message,
                statusCode: StatusCodes.Status400BadRequest,
                title:      "Status Update Failed");
        }
    }

    // POST /api/users/{id}/roles
    [HttpPost("{id}/roles")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AssignRole(
        string                       id,
        [FromBody] RoleRequest        request,
        CancellationToken ct)
    {
        try
        {
            await userManagementService.AssignRoleAsync(id, request.Role, CurrentUserId, ct);
            return NoContent();
        }
        catch (UnauthorizedAccessException ex)
        {
            return Problem(
                detail:     ex.Message,
                statusCode: StatusCodes.Status403Forbidden,
                title:      "Forbidden");
        }
        catch (KeyNotFoundException ex)
        {
            return Problem(
                detail:     ex.Message,
                statusCode: StatusCodes.Status404NotFound,
                title:      "Not Found");
        }
        catch (InvalidOperationException ex)
        {
            return Problem(
                detail:     ex.Message,
                statusCode: StatusCodes.Status400BadRequest,
                title:      "Role Assignment Failed");
        }
    }

    // DELETE /api/users/{id}/roles/{role}
    [HttpDelete("{id}/roles/{role}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RemoveRole(
        string id,
        string role,
        CancellationToken ct)
    {
        try
        {
            await userManagementService.RemoveRoleAsync(id, role, ct);
            return NoContent();
        }
        catch (KeyNotFoundException ex)
        {
            return Problem(
                detail:     ex.Message,
                statusCode: StatusCodes.Status404NotFound,
                title:      "Not Found");
        }
        catch (InvalidOperationException ex)
        {
            return Problem(
                detail:     ex.Message,
                statusCode: StatusCodes.Status400BadRequest,
                title:      "Role Removal Failed");
        }
    }
}

// ── Local request/response types ──────────────────────────────────────────────

public record UpdateStatusRequest(string Status);
public record RoleRequest(string Role);

