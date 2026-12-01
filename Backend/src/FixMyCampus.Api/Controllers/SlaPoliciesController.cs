using FixMyCampus.Application.DTOs.Common;
using FixMyCampus.Application.DTOs.Sla;
using FixMyCampus.Application.Interfaces.Sla;
using FixMyCampus.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FixMyCampus.Api.Controllers;

[ApiController]
[Route("api/sla-policies")]
[Authorize(Roles = $"{AppRoles.SystemAdmin},{AppRoles.CentralAdmin}")]
public class SlaPoliciesController(ISlaService slaService) : ControllerBase
{
    /// <summary>
    /// Gets paginated SLA policies (§7.2).
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(PaginatedResponse<SlaPolicyDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        var result = await slaService.GetPoliciesAsync(page, pageSize, ct);
        return Ok(result);
    }

    /// <summary>
    /// Gets an SLA policy by ID (§7.2).
    /// </summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(SlaPolicyDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById([FromRoute] Guid id, CancellationToken ct)
    {
        var result = await slaService.GetPolicyByIdAsync(id, ct);
        return Ok(result);
    }

    /// <summary>
    /// Creates a new SLA policy (§7.2).
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(SlaPolicyDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Create([FromBody] CreateSlaPolicyRequest request, CancellationToken ct)
    {
        var result = await slaService.CreatePolicyAsync(request, ct);
        return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
    }

    /// <summary>
    /// Updates an existing SLA policy (§7.2).
    /// </summary>
    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(SlaPolicyDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Update([FromRoute] Guid id, [FromBody] UpdateSlaPolicyRequest request, CancellationToken ct)
    {
        var result = await slaService.UpdatePolicyAsync(id, request, ct);
        return Ok(result);
    }

    /// <summary>
    /// Deactivates an SLA policy (§7.2).
    /// </summary>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete([FromRoute] Guid id, CancellationToken ct)
    {
        await slaService.DeletePolicyAsync(id, ct);
        return NoContent();
    }
}
