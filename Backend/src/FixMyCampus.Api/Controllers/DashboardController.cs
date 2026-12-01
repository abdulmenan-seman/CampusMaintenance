using System.Security.Claims;
using FixMyCampus.Application.DTOs.Dashboard;
using FixMyCampus.Application.Interfaces.Dashboard;
using FixMyCampus.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FixMyCampus.Api.Controllers;

[ApiController]
[Route("api/dashboard")]
[Authorize(Policy = "RequireAuthenticated")]
public class DashboardController(IDashboardService dashboardService) : ControllerBase
{
    private string CurrentUserId =>
        User.FindFirstValue("sub")
        ?? User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? string.Empty;

    /// <summary>
    /// Gets the role-specific dashboard metrics and recent tickets for reporters (§8.1, §13.12).
    /// </summary>
    [HttpGet("reporter")]
    [ProducesResponseType(typeof(ReporterDashboardDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetReporterDashboard(CancellationToken ct)
    {
        var result = await dashboardService.GetReporterDashboardAsync(CurrentUserId, ct);
        return Ok(result);
    }

    /// <summary>
    /// Gets the technician dashboard with assigned tickets, active counts, and SLA deadlines (§8.2, §13.12).
    /// </summary>
    [HttpGet("technician")]
    [Authorize(Roles = AppRoles.Technician)]
    [ProducesResponseType(typeof(TechnicianDashboardDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetTechnicianDashboard(CancellationToken ct)
    {
        var result = await dashboardService.GetTechnicianDashboardAsync(CurrentUserId, ct);
        return Ok(result);
    }

    /// <summary>
    /// Gets the campus administrator dashboard for an authorized campus (§8.3, §13.12).
    /// </summary>
    [HttpGet("campus-admin")]
    [Authorize(Roles = $"{AppRoles.CampusAdmin},{AppRoles.CentralAdmin},{AppRoles.SystemAdmin}")]
    [ProducesResponseType(typeof(CampusAdminDashboardDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetCampusAdminDashboard([FromQuery] Guid? campusId, CancellationToken ct)
    {
        var result = await dashboardService.GetCampusAdminDashboardAsync(CurrentUserId, campusId, ct);
        return Ok(result);
    }

    /// <summary>
    /// Gets the central administrator cross-campus operations dashboard (§8.4, §13.12).
    /// </summary>
    [HttpGet("central-admin")]
    [Authorize(Roles = $"{AppRoles.CentralAdmin},{AppRoles.SystemAdmin}")]
    [ProducesResponseType(typeof(CentralAdminDashboardDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetCentralAdminDashboard(CancellationToken ct)
    {
        var result = await dashboardService.GetCentralAdminDashboardAsync(ct);
        return Ok(result);
    }

    /// <summary>
    /// Gets the system administrator platform health, outbox, and security audit dashboard (§8.5, §13.12).
    /// </summary>
    [HttpGet("system-admin")]
    [Authorize(Roles = AppRoles.SystemAdmin)]
    [ProducesResponseType(typeof(SystemAdminDashboardDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetSystemAdminDashboard(CancellationToken ct)
    {
        var result = await dashboardService.GetSystemAdminDashboardAsync(ct);
        return Ok(result);
    }
}
