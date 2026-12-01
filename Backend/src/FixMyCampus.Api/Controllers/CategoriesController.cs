using FixMyCampus.Application.DTOs.Categories;
using FixMyCampus.Application.Interfaces.Categories;
using FixMyCampus.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FixMyCampus.Api.Controllers;

[ApiController]
[Route("api/categories")]
[Authorize(Policy = "RequireAuthenticated")]
public class CategoriesController(ICategoryService categoryService) : ControllerBase
{
    [HttpPost]
    [Authorize(Roles = $"{AppRoles.SystemAdmin},{AppRoles.CentralAdmin},{AppRoles.CampusAdmin}")]
    [ProducesResponseType(typeof(CategoryDetailsDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Create([FromBody] CreateCategoryRequest request, CancellationToken ct)
    {
        var result = await categoryService.CreateAsync(request, ct);
        return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
    }

    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll([FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default)
    {
        var result = await categoryService.GetAllAsync(page, pageSize, ct);
        return Ok(result);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(CategoryDetailsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        var result = await categoryService.GetByIdAsync(id, ct);
        return Ok(result);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = $"{AppRoles.SystemAdmin},{AppRoles.CentralAdmin},{AppRoles.CampusAdmin}")]
    [ProducesResponseType(typeof(CategoryDetailsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateCategoryRequest request, CancellationToken ct)
    {
        var result = await categoryService.UpdateAsync(id, request, ct);
        return Ok(result);
    }

    [HttpPost("{id:guid}/skills")]
    [Authorize(Roles = $"{AppRoles.SystemAdmin},{AppRoles.CentralAdmin},{AppRoles.CampusAdmin}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AddRequiredSkill(Guid id, [FromBody] Guid skillId, CancellationToken ct)
    {
        await categoryService.AddRequiredSkillAsync(id, skillId, ct);
        return NoContent();
    }

    [HttpDelete("{id:guid}/skills/{skillId:guid}")]
    [Authorize(Roles = $"{AppRoles.SystemAdmin},{AppRoles.CentralAdmin},{AppRoles.CampusAdmin}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RemoveRequiredSkill(Guid id, Guid skillId, CancellationToken ct)
    {
        await categoryService.RemoveRequiredSkillAsync(id, skillId, ct);
        return NoContent();
    }

    [HttpPatch("{id:guid}/activate")]
    [Authorize(Roles = $"{AppRoles.SystemAdmin},{AppRoles.CentralAdmin},{AppRoles.CampusAdmin}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Activate(Guid id, CancellationToken ct)
    {
        await categoryService.ActivateAsync(id, ct);
        return NoContent();
    }

    [HttpPatch("{id:guid}/deactivate")]
    [Authorize(Roles = $"{AppRoles.SystemAdmin},{AppRoles.CentralAdmin},{AppRoles.CampusAdmin}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Deactivate(Guid id, CancellationToken ct)
    {
        await categoryService.DeactivateAsync(id, ct);
        return NoContent();
    }
}
