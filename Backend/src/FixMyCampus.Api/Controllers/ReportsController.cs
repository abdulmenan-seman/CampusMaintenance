using System.Security.Claims;
using FixMyCampus.Application.DTOs.Reports;
using FixMyCampus.Application.Interfaces.Reports;
using FixMyCampus.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FixMyCampus.Api.Controllers;

[ApiController]
[Route("api/reports")]
[Authorize(Policy = "RequireAuthenticated")]
public class ReportsController(IReportingService reportingService) : ControllerBase
{
    private string CurrentUserId =>
        User.FindFirstValue("sub")
        ?? User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? string.Empty;

    /// <summary>
    /// Generates filtered ticket summary and listing reports (§8.6, §13.12).
    /// </summary>
    [HttpGet("tickets")]
    [Authorize(Roles = $"{AppRoles.CampusAdmin},{AppRoles.CentralAdmin},{AppRoles.SystemAdmin}")]
    [ProducesResponseType(typeof(TicketReportDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetTicketReport([FromQuery] TicketReportQuery query, CancellationToken ct)
    {
        var result = await reportingService.GetTicketReportAsync(query, CurrentUserId, ct);
        return Ok(result);
    }

    /// <summary>
    /// Generates SLA compliance metrics and resolution duration reports (§8.6, §13.12).
    /// </summary>
    [HttpGet("sla")]
    [Authorize(Roles = $"{AppRoles.CampusAdmin},{AppRoles.CentralAdmin},{AppRoles.SystemAdmin}")]
    [ProducesResponseType(typeof(SlaComplianceReportDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetSlaReport([FromQuery] SlaReportQuery query, CancellationToken ct)
    {
        var result = await reportingService.GetSlaReportAsync(query, CurrentUserId, ct);
        return Ok(result);
    }

    /// <summary>
    /// Generates technician performance, workload, and completion metrics (§8.6, §13.12).
    /// </summary>
    [HttpGet("technicians")]
    [Authorize(Roles = $"{AppRoles.CampusAdmin},{AppRoles.CentralAdmin},{AppRoles.SystemAdmin}")]
    [ProducesResponseType(typeof(IReadOnlyList<TechnicianPerformanceReportDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetTechnicianReport(
        [FromQuery] DateTimeOffset? fromDate,
        [FromQuery] DateTimeOffset? toDate,
        [FromQuery] Guid? campusId,
        CancellationToken ct)
    {
        var result = await reportingService.GetTechnicianPerformanceReportAsync(fromDate, toDate, campusId, CurrentUserId, ct);
        return Ok(result);
    }

    /// <summary>
    /// Generates cross-campus comparative performance and compliance reports (§8.6, §13.12).
    /// </summary>
    [HttpGet("campuses")]
    [Authorize(Roles = $"{AppRoles.CentralAdmin},{AppRoles.SystemAdmin}")]
    [ProducesResponseType(typeof(IReadOnlyList<CampusComparisonReportDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetCampusComparisonReport(
        [FromQuery] DateTimeOffset? fromDate,
        [FromQuery] DateTimeOffset? toDate,
        CancellationToken ct)
    {
        var result = await reportingService.GetCampusComparisonReportAsync(fromDate, toDate, CurrentUserId, ct);
        return Ok(result);
    }
}
