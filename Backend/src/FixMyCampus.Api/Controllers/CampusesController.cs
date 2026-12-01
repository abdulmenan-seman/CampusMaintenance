using System.Security.Claims;
using FixMyCampus.Application.DTOs.Campuses;
using FixMyCampus.Application.Interfaces.Campuses;
using FixMyCampus.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FixMyCampus.Api.Controllers;

[ApiController]
[Route("api/campuses")]
[Authorize(Policy = "RequireAuthenticated")]
public class CampusesController(ICampusService campusService) : ControllerBase
{
    private string CurrentUserId =>
        User.FindFirstValue("sub")
        ?? User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? string.Empty;

    [HttpPost]
    [Authorize(Roles = $"{AppRoles.SystemAdmin},{AppRoles.CentralAdmin}")]
    [ProducesResponseType(typeof(CampusDetailsDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Create([FromBody] CreateCampusRequest request, CancellationToken ct)
    {
        var result = await campusService.CreateAsync(request, ct);
        return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
    }

    /// <summary>
    /// Gets the campuses the current user is authorized to manage (§2.4, §15.6, §20.3).
    /// For CentralAdmin and SystemAdmin, returns all active campuses.
    /// For CampusAdmin, returns only campuses where the user holds active UserCampusAccess.
    /// </summary>
    [HttpGet("my-campuses")]
    [ProducesResponseType(typeof(IEnumerable<CampusListDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMyCampuses(CancellationToken ct)
    {
        var result = await campusService.GetAuthorizedCampusesForUserAsync(CurrentUserId, ct);
        return Ok(result);
    }

    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll([FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default)
    {
        var result = await campusService.GetAllAsync(page, pageSize, ct);
        return Ok(result);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(CampusDetailsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        var result = await campusService.GetByIdAsync(id, ct);
        return Ok(result);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = $"{AppRoles.SystemAdmin},{AppRoles.CentralAdmin}")]
    [ProducesResponseType(typeof(CampusDetailsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateCampusRequest request, CancellationToken ct)
    {
        var result = await campusService.UpdateAsync(id, request, ct);
        return Ok(result);
    }

    [HttpPatch("{id:guid}/activate")]
    [Authorize(Roles = $"{AppRoles.SystemAdmin},{AppRoles.CentralAdmin}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Activate(Guid id, CancellationToken ct)
    {
        await campusService.ActivateAsync(id, ct);
        return NoContent();
    }

    [HttpPatch("{id:guid}/deactivate")]
    [Authorize(Roles = $"{AppRoles.SystemAdmin},{AppRoles.CentralAdmin}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Deactivate(Guid id, CancellationToken ct)
    {
        await campusService.DeactivateAsync(id, ct);
        return NoContent();
    }
}
