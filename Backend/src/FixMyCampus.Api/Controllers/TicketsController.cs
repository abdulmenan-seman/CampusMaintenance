using System.Security.Claims;
using FixMyCampus.Application.DTOs.Common;
using FixMyCampus.Application.DTOs.Maintenance;
using FixMyCampus.Application.DTOs.Technicians;
using FixMyCampus.Application.DTOs.Tickets;
using FixMyCampus.Application.Interfaces.Technicians;
using FixMyCampus.Application.Interfaces.Tickets;
using FixMyCampus.Domain.Constants;
using FixMyCampus.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FixMyCampus.Api.Controllers;

[ApiController]
[Route("api/tickets")]
[Authorize(Policy = "RequireAuthenticated")]
public class TicketsController(
    ITicketService ticketService,
    ITechnicianRecommendationEngine recommendationEngine) : ControllerBase
{
    private string CurrentUserId =>
        User.FindFirstValue("sub")
        ?? User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? string.Empty;

    [HttpPost]
    [ProducesResponseType(typeof(TicketDetailsDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Create([FromBody] CreateTicketRequest request, CancellationToken ct)
    {
        var result = await ticketService.CreateAsync(request, CurrentUserId, ct);
        return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
    }

    [HttpGet]
    [Authorize(Roles = $"{AppRoles.SystemAdmin},{AppRoles.CentralAdmin},{AppRoles.CampusAdmin}")]
    [ProducesResponseType(typeof(PaginatedResponse<TicketListDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] TicketPriority? priority = null,
        [FromQuery] TicketStatus? status = null,
        [FromQuery] bool? escalatedOnly = null,
        [FromQuery] bool? supportRequestsOnly = null,
        [FromQuery] Guid? campusId = null,
        CancellationToken ct = default)
    {
        var result = await ticketService.GetAllAsync(page, pageSize, priority, status, escalatedOnly, supportRequestsOnly, campusId, ct);
        return Ok(result);
    }

    [HttpGet("mine")]
    [ProducesResponseType(typeof(PaginatedResponse<TicketListDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetMyTickets(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] TicketStatus? status = null,
        CancellationToken ct = default)
    {
        if (!Guid.TryParse(CurrentUserId, out var reporterId))
            return Unauthorized();

        var result = await ticketService.GetMyTicketsAsync(reporterId, page, pageSize, status, ct);
        return Ok(result);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(TicketDetailsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        var result = await ticketService.GetByIdAsync(id, ct);
        return Ok(result);
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(TicketDetailsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateByReporter(Guid id, [FromBody] UpdateTicketRequest request, CancellationToken ct)
    {
        var result = await ticketService.UpdateByReporterAsync(id, request, CurrentUserId, ct);
        return Ok(result);
    }

    // ── Phase 3: Administrative Triage & Review ────────────────────────────────

    [HttpGet("admin-queue")]
    [Authorize(Roles = $"{AppRoles.SystemAdmin},{AppRoles.CentralAdmin},{AppRoles.CampusAdmin}")]
    [ProducesResponseType(typeof(PaginatedResponse<AdminTicketListDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAdminQueue([FromQuery] AdminTicketQueueQuery query, CancellationToken ct)
    {
        var result = await ticketService.GetAdminQueueAsync(query, CurrentUserId, ct);
        return Ok(result);
    }

    [HttpPost("{id:guid}/approve")]
    [Authorize(Roles = $"{AppRoles.CentralAdmin},{AppRoles.CampusAdmin}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Approve(Guid id, CancellationToken ct)
    {
        await ticketService.ApproveAsync(id, CurrentUserId, ct);
        return NoContent();
    }

    [HttpPost("{id:guid}/reject")]
    [Authorize(Roles = $"{AppRoles.CentralAdmin},{AppRoles.CampusAdmin}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Reject(Guid id, [FromBody] RejectTicketRequest request, CancellationToken ct)
    {
        await ticketService.RejectAsync(id, request, CurrentUserId, ct);
        return NoContent();
    }

    [HttpPatch("{id:guid}/priority")]
    [Authorize(Roles = $"{AppRoles.CentralAdmin},{AppRoles.CampusAdmin}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ChangePriority(Guid id, [FromBody] ChangePriorityRequest request, CancellationToken ct)
    {
        await ticketService.ChangePriorityAsync(id, request, CurrentUserId, ct);
        return NoContent();
    }

    // ── Phase 3: Duplicate Detection & Decisions (Spec §4.9) ───────────────────

    [HttpGet("{id:guid}/possible-duplicates")]
    [Authorize(Roles = $"{AppRoles.CentralAdmin},{AppRoles.CampusAdmin}")]
    [ProducesResponseType(typeof(IReadOnlyList<PossibleDuplicateDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetPossibleDuplicates(Guid id, CancellationToken ct)
    {
        var result = await ticketService.GetPossibleDuplicatesAsync(id, CurrentUserId, ct);
        return Ok(result);
    }

    [HttpPost("{id:guid}/duplicates/confirm")]
    [Authorize(Roles = $"{AppRoles.CentralAdmin},{AppRoles.CampusAdmin}")]
    [ProducesResponseType(typeof(DuplicateDecisionDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ConfirmDuplicate(Guid id, [FromBody] ConfirmDuplicateRequest request, CancellationToken ct)
    {
        var result = await ticketService.ConfirmDuplicateAsync(id, request, CurrentUserId, ct);
        return Ok(result);
    }

    [HttpPost("{id:guid}/duplicates/dismiss")]
    [Authorize(Roles = $"{AppRoles.CentralAdmin},{AppRoles.CampusAdmin}")]
    [ProducesResponseType(typeof(DuplicateDecisionDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DismissDuplicate(Guid id, [FromBody] DismissDuplicateRequest request, CancellationToken ct)
    {
        var result = await ticketService.DismissDuplicateAsync(id, request, CurrentUserId, ct);
        return Ok(result);
    }

    // ── Reopening Lifecycle (Spec §4.18) ──────────────────────────────────────

    [HttpPost("{id:guid}/reopen-requests")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> SubmitReopenRequest(Guid id, [FromBody] CreateReopenRequest request, CancellationToken ct)
    {
        await ticketService.SubmitReopenRequestAsync(id, request, CurrentUserId, ct);
        return Ok();
    }

    [HttpPost("{id:guid}/reopen")]
    [Authorize(Roles = $"{AppRoles.SystemAdmin},{AppRoles.CentralAdmin},{AppRoles.CampusAdmin}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Reopen(Guid id, [FromBody] ReopenTicketRequest? request = null, CancellationToken ct = default)
    {
        await ticketService.ReopenAsync(id, request, CurrentUserId, ct);
        return NoContent();
    }

    [HttpPost("{id:guid}/reopen-requests/reject")]
    [Authorize(Roles = $"{AppRoles.SystemAdmin},{AppRoles.CentralAdmin},{AppRoles.CampusAdmin}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RejectReopenRequest(Guid id, [FromBody] RejectReopenRequest request, CancellationToken ct)
    {
        await ticketService.RejectReopenRequestAsync(id, request, CurrentUserId, ct);
        return NoContent();
    }

    [HttpPost("{id:guid}/request-support")]
    [Authorize(Roles = $"{AppRoles.SystemAdmin},{AppRoles.CampusAdmin}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RequestCentralSupport(Guid id, [FromBody] RequestCentralSupportRequest request, CancellationToken ct)
    {
        await ticketService.RequestCentralSupportAsync(id, request, CurrentUserId, ct);
        return NoContent();
    }

    // ── History, Comments, & Attachments ──────────────────────────────────────

    [HttpGet("{id:guid}/history")]
    [ProducesResponseType(typeof(IReadOnlyList<TicketHistoryDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetHistory(Guid id, CancellationToken ct)
    {
        var result = await ticketService.GetHistoryAsync(id, ct);
        return Ok(result);
    }

    [HttpPost("{id:guid}/comments")]
    [ProducesResponseType(typeof(TicketCommentDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AddComment(Guid id, [FromBody] CreateCommentRequest request, CancellationToken ct)
    {
        var result = await ticketService.AddCommentAsync(id, request, CurrentUserId, ct);
        return CreatedAtAction(nameof(GetComments), new { id }, result);
    }

    [HttpGet("{id:guid}/comments")]
    [ProducesResponseType(typeof(IReadOnlyList<TicketCommentDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetComments(Guid id, CancellationToken ct)
    {
        var result = await ticketService.GetCommentsAsync(id, CurrentUserId, ct);
        return Ok(result);
    }

    [HttpPost("{id:guid}/attachments")]
    [Consumes("multipart/form-data")]
    [ProducesResponseType(typeof(TicketAttachmentDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UploadAttachment(Guid id, IFormFile file, CancellationToken ct)
    {
        if (file is null || file.Length == 0)
            return BadRequest("A valid file must be provided.");

        await using var stream = file.OpenReadStream();
        var result = await ticketService.AddAttachmentAsync(
            id,
            stream,
            file.FileName,
            file.ContentType,
            file.Length,
            CurrentUserId,
            ct);

        return CreatedAtAction(nameof(GetAttachments), new { id }, result);
    }

    [HttpGet("{id:guid}/attachments")]
    [ProducesResponseType(typeof(IReadOnlyList<TicketAttachmentDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetAttachments(Guid id, CancellationToken ct)
    {
        var result = await ticketService.GetAttachmentsAsync(id, ct);
        return Ok(result);
    }

    [HttpGet("attachments/{attachmentId:guid}/download")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DownloadAttachment(Guid attachmentId, CancellationToken ct)
    {
        var (stream, contentType, fileName) = await ticketService.DownloadAttachmentAsync(attachmentId, ct);
        return File(stream, contentType, fileName);
    }

    // ── Phase 4: Technician Assignment & Recommendation Endpoints ─────────────

    [HttpGet("{id:guid}/recommended-technicians")]
    [Authorize(Roles = $"{AppRoles.CentralAdmin},{AppRoles.CampusAdmin}")]
    [ProducesResponseType(typeof(IReadOnlyList<RecommendedTechnicianDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetRecommendedTechnicians(Guid id, [FromQuery] bool includeCrossCampus = false, CancellationToken ct = default)
    {
        var result = await recommendationEngine.GetRecommendationsForTicketAsync(id, includeCrossCampus, ct);
        return Ok(result);
    }

    [HttpPost("{id:guid}/assign")]
    [Authorize(Roles = $"{AppRoles.CentralAdmin},{AppRoles.CampusAdmin}")]
    [ProducesResponseType(typeof(TicketAssignmentDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Assign(Guid id, [FromBody] AssignTechnicianRequest request, CancellationToken ct)
    {
        var result = await ticketService.AssignTechnicianAsync(id, request, CurrentUserId, ct);
        return Ok(result);
    }

    [HttpPost("{id:guid}/reassign")]
    [Authorize(Roles = $"{AppRoles.CentralAdmin},{AppRoles.CampusAdmin}")]
    [ProducesResponseType(typeof(TicketAssignmentDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Reassign(Guid id, [FromBody] ReassignTechnicianRequest request, CancellationToken ct)
    {
        var result = await ticketService.ReassignTechnicianAsync(id, request, CurrentUserId, ct);
        return Ok(result);
    }

    [HttpGet("{id:guid}/assignments")]
    [Authorize(Roles = $"{AppRoles.SystemAdmin},{AppRoles.CentralAdmin},{AppRoles.CampusAdmin},{AppRoles.Technician}")]
    [ProducesResponseType(typeof(IReadOnlyList<TicketAssignmentDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetAssignments(Guid id, CancellationToken ct)
    {
        var result = await ticketService.GetTicketAssignmentsAsync(id, ct);
        return Ok(result);
    }

    // ── Phase 5: Work Execution Lifecycle (Spec §13.9) ────────────────────────

    [HttpPost("{id:guid}/start-work")]
    [Authorize(Roles = AppRoles.Technician)]
    [ProducesResponseType(typeof(TicketDetailsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> StartWork(Guid id, CancellationToken ct)
    {
        var result = await ticketService.StartWorkAsync(id, CurrentUserId, ct);
        return Ok(result);
    }

    [HttpPost("{id:guid}/hold")]
    [Authorize(Roles = AppRoles.Technician)]
    [ProducesResponseType(typeof(TicketDetailsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> PlaceOnHold(Guid id, [FromBody] HoldTicketRequest request, CancellationToken ct)
    {
        var result = await ticketService.PlaceOnHoldAsync(id, request, CurrentUserId, ct);
        return Ok(result);
    }

    [HttpPost("{id:guid}/resume")]
    [Authorize(Roles = AppRoles.Technician)]
    [ProducesResponseType(typeof(TicketDetailsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ResumeWork(Guid id, CancellationToken ct)
    {
        var result = await ticketService.ResumeWorkAsync(id, CurrentUserId, ct);
        return Ok(result);
    }

    // ── Phase 5: Work Logs (Spec §13.9) ───────────────────────────────────────

    [HttpPost("{id:guid}/work-logs")]
    [Authorize(Roles = AppRoles.Technician)]
    [ProducesResponseType(typeof(WorkLogDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AddWorkLog(Guid id, [FromBody] CreateWorkLogRequest request, CancellationToken ct)
    {
        var result = await ticketService.AddWorkLogAsync(id, request, CurrentUserId, ct);
        return CreatedAtAction(nameof(GetWorkLogs), new { id }, result);
    }

    [HttpGet("{id:guid}/work-logs")]
    [Authorize(Roles = $"{AppRoles.SystemAdmin},{AppRoles.CentralAdmin},{AppRoles.CampusAdmin},{AppRoles.Technician}")]
    [ProducesResponseType(typeof(IReadOnlyList<WorkLogDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetWorkLogs(Guid id, CancellationToken ct)
    {
        var result = await ticketService.GetWorkLogsAsync(id, ct);
        return Ok(result);
    }

    // ── Phase 5: Completion Submissions & Evidence Linking (Spec §13.9, §22.5) ─

    [HttpPost("{id:guid}/completions")]
    [Authorize(Roles = AppRoles.Technician)]
    [ProducesResponseType(typeof(TicketCompletionDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> SubmitCompletion(Guid id, [FromBody] SubmitCompletionRequest request, CancellationToken ct)
    {
        var result = await ticketService.SubmitCompletionAsync(id, request, CurrentUserId, ct);
        return CreatedAtAction(nameof(GetCompletions), new { id }, result);
    }

    [HttpGet("{id:guid}/completions")]
    [Authorize(Roles = $"{AppRoles.SystemAdmin},{AppRoles.CentralAdmin},{AppRoles.CampusAdmin},{AppRoles.Technician}")]
    [ProducesResponseType(typeof(IReadOnlyList<TicketCompletionDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetCompletions(Guid id, CancellationToken ct)
    {
        var result = await ticketService.GetCompletionsAsync(id, ct);
        return Ok(result);
    }

    // ── Phase 5: Independent Verification & Return for Rework (Spec §13.9) ────

    [HttpPost("{id:guid}/completions/{completionId:guid}/verify")]
    [Authorize(Roles = $"{AppRoles.CentralAdmin},{AppRoles.CampusAdmin}")]
    [ProducesResponseType(typeof(TicketCompletionDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> VerifyCompletion(Guid id, Guid completionId, [FromBody] VerifyCompletionRequest? request = null, CancellationToken ct = default)
    {
        var result = await ticketService.VerifyCompletionAsync(id, completionId, request ?? new VerifyCompletionRequest(), CurrentUserId, ct);
        return Ok(result);
    }

    [HttpPost("{id:guid}/completions/{completionId:guid}/return-for-rework")]
    [Authorize(Roles = $"{AppRoles.CentralAdmin},{AppRoles.CampusAdmin}")]
    [ProducesResponseType(typeof(TicketCompletionDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ReturnForRework(Guid id, Guid completionId, [FromBody] ReturnForReworkRequest request, CancellationToken ct)
    {
        var result = await ticketService.ReturnForReworkAsync(id, completionId, request, CurrentUserId, ct);
        return Ok(result);
    }
}
