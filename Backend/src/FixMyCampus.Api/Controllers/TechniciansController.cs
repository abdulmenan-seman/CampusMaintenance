using System.Security.Claims;
using FixMyCampus.Application.DTOs.Maintenance;
using FixMyCampus.Application.DTOs.Technicians;
using FixMyCampus.Application.Interfaces.Technicians;
using FixMyCampus.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FixMyCampus.Api.Controllers;

[ApiController]
[Route("api/technicians")]
[Authorize(Policy = "RequireAuthenticated")]
public class TechniciansController(ITechnicianService technicianService) : ControllerBase
{
    private string CurrentUserId =>
        User.FindFirstValue("sub")
        ?? User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? string.Empty;

    // ── Phase 5: Technician Active Assignments & Profile (Spec §13.7) ───────────
    [HttpGet("me")]
    [Authorize(Roles = AppRoles.Technician)]
    [ProducesResponseType(typeof(TechnicianDetailsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetMyProfile(CancellationToken ct)
    {
        var result = await technicianService.GetByUserIdAsync(CurrentUserId, ct);
        return Ok(result);
    }

    [HttpGet("user/{userId:guid}")]
    [Authorize(Roles = $"{AppRoles.SystemAdmin},{AppRoles.CentralAdmin},{AppRoles.CampusAdmin}")]
    [ProducesResponseType(typeof(TechnicianDetailsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetByUserId(Guid userId, CancellationToken ct)
    {
        var result = await technicianService.GetByUserIdAsync(userId.ToString(), ct);
        return Ok(result);
    }

    [HttpGet("me/assignments")]
    [Authorize(Roles = AppRoles.Technician)]
    [ProducesResponseType(typeof(IReadOnlyList<TechnicianAssignmentSummaryDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMyAssignments(CancellationToken ct)
    {
        var result = await technicianService.GetMyAssignmentsAsync(CurrentUserId, ct);
        return Ok(result);
    }
    [HttpPost]
    [Authorize(Roles = $"{AppRoles.SystemAdmin},{AppRoles.CentralAdmin},{AppRoles.CampusAdmin}")]
    [ProducesResponseType(typeof(TechnicianDetailsDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Create([FromBody] CreateTechnicianProfileRequest request, CancellationToken ct)
    {
        var result = await technicianService.CreateAsync(request, ct);
        return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
    }

    [HttpGet]
    [Authorize(Roles = $"{AppRoles.SystemAdmin},{AppRoles.CentralAdmin},{AppRoles.CampusAdmin}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] Guid? campusId = null,
        CancellationToken ct = default)
    {
        var result = await technicianService.GetAllAsync(page, pageSize, campusId, CurrentUserId, ct);
        return Ok(result);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(TechnicianDetailsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        var result = await technicianService.GetByIdAsync(id, ct);
        return Ok(result);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = $"{AppRoles.SystemAdmin},{AppRoles.CentralAdmin},{AppRoles.CampusAdmin}")]
    [ProducesResponseType(typeof(TechnicianDetailsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateTechnicianProfileRequest request, CancellationToken ct)
    {
        var result = await technicianService.UpdateAsync(id, request, ct);
        return Ok(result);
    }

    [HttpPost("{id:guid}/skills")]
    [Authorize(Roles = $"{AppRoles.SystemAdmin},{AppRoles.CentralAdmin},{AppRoles.CampusAdmin}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AddSkill(Guid id, [FromBody] AssignTechnicianSkillRequest request, CancellationToken ct)
    {
        await technicianService.AddSkillAsync(id, request.SkillId, ct);
        return NoContent();
    }

    [HttpDelete("{id:guid}/skills/{skillId:guid}")]
    [Authorize(Roles = $"{AppRoles.SystemAdmin},{AppRoles.CentralAdmin},{AppRoles.CampusAdmin}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RemoveSkill(Guid id, Guid skillId, CancellationToken ct)
    {
        await technicianService.RemoveSkillAsync(id, skillId, ct);
        return NoContent();
    }

    [HttpPut("{id:guid}/skills")]
    [Authorize(Roles = $"{AppRoles.SystemAdmin},{AppRoles.CentralAdmin},{AppRoles.CampusAdmin}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> SyncSkills(Guid id, [FromBody] IEnumerable<Guid> skillIds, CancellationToken ct)
    {
        await technicianService.SyncSkillsAsync(id, skillIds, ct);
        return NoContent();
    }

    [HttpPost("{id:guid}/campus-authorizations")]
    [Authorize(Roles = $"{AppRoles.SystemAdmin},{AppRoles.CentralAdmin}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AuthorizeCampus(Guid id, [FromBody] AuthorizeTechnicianCampusRequest request, CancellationToken ct)
    {
        var userId = User.FindFirstValue("sub") ?? User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        await technicianService.AuthorizeCampusAsync(id, request, userId, ct);
        return NoContent();
    }

    [HttpDelete("{id:guid}/campus-authorizations/{campusId:guid}")]
    [Authorize(Roles = $"{AppRoles.SystemAdmin},{AppRoles.CentralAdmin}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RevokeCampus(Guid id, Guid campusId, CancellationToken ct)
    {
        var userId = User.FindFirstValue("sub") ?? User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        await technicianService.RevokeCampusAsync(id, campusId, userId, ct);
        return NoContent();
    }

    [HttpPut("{id:guid}/campuses")]
    [Authorize(Roles = $"{AppRoles.SystemAdmin},{AppRoles.CentralAdmin}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> SyncCampuses(Guid id, [FromBody] IEnumerable<Guid> campusIds, CancellationToken ct)
    {
        var userId = User.FindFirstValue("sub") ?? User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        await technicianService.SyncCampusesAsync(id, campusIds, userId, ct);
        return NoContent();
    }

    [HttpPatch("{id:guid}/activate")]
    [Authorize(Roles = $"{AppRoles.SystemAdmin},{AppRoles.CentralAdmin},{AppRoles.CampusAdmin}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Activate(Guid id, CancellationToken ct)
    {
        await technicianService.ActivateAsync(id, ct);
        return NoContent();
    }

    [HttpPatch("{id:guid}/deactivate")]
    [Authorize(Roles = $"{AppRoles.SystemAdmin},{AppRoles.CentralAdmin},{AppRoles.CampusAdmin}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Deactivate(Guid id, CancellationToken ct)
    {
        await technicianService.DeactivateAsync(id, ct);
        return NoContent();
    }
}
