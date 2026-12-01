using FixMyCampus.Application.DTOs.Common;
using FixMyCampus.Application.DTOs.Maintenance;
using FixMyCampus.Application.DTOs.Tickets;
using FixMyCampus.Domain.Enums;

namespace FixMyCampus.Application.Interfaces.Tickets;

public interface ITicketService
{
    Task<TicketDetailsDto> CreateAsync(CreateTicketRequest request, string reporterUserId, CancellationToken ct);
    Task<TicketDetailsDto> GetByIdAsync(Guid id, CancellationToken ct);
    Task<PaginatedResponse<TicketListDto>> GetAllAsync(
        int page,
        int pageSize,
        TicketPriority? priority = null,
        TicketStatus? status = null,
        bool? escalatedOnly = null,
        bool? supportRequestsOnly = null,
        Guid? campusId = null,
        CancellationToken ct = default);
    Task<PaginatedResponse<TicketListDto>> GetMyTicketsAsync(Guid reporterId, int page, int pageSize, TicketStatus? status, CancellationToken ct);
    Task<TicketDetailsDto> UpdateByReporterAsync(Guid id, UpdateTicketRequest request, string reporterUserId, CancellationToken ct);
    Task<IReadOnlyList<TicketHistoryDto>> GetHistoryAsync(Guid id, CancellationToken ct);

    // ── Phase 3: Administrative Triage & Review ────────────────────────────────
    Task<PaginatedResponse<AdminTicketListDto>> GetAdminQueueAsync(AdminTicketQueueQuery query, string adminUserId, CancellationToken ct);
    Task ApproveAsync(Guid id, string adminUserId, CancellationToken ct);
    Task RejectAsync(Guid id, RejectTicketRequest request, string adminUserId, CancellationToken ct);
    Task ChangePriorityAsync(Guid id, ChangePriorityRequest request, string adminUserId, CancellationToken ct);

    // ── Phase 3: Duplicate Detection & Decisions ───────────────────────────────
    Task<IReadOnlyList<PossibleDuplicateDto>> GetPossibleDuplicatesAsync(Guid ticketId, string adminUserId, CancellationToken ct);
    Task<DuplicateDecisionDto> ConfirmDuplicateAsync(Guid ticketId, ConfirmDuplicateRequest request, string adminUserId, CancellationToken ct);
    Task<DuplicateDecisionDto> DismissDuplicateAsync(Guid ticketId, DismissDuplicateRequest request, string adminUserId, CancellationToken ct);

    // ── Reopening Lifecycle ───────────────────────────────────────────────────
    Task SubmitReopenRequestAsync(Guid id, CreateReopenRequest request, string reporterUserId, CancellationToken ct);
    Task ReopenAsync(Guid id, string adminUserId, CancellationToken ct);
    Task ReopenAsync(Guid id, ReopenTicketRequest? request, string adminUserId, CancellationToken ct);
    Task RejectReopenRequestAsync(Guid id, RejectReopenRequest request, string adminUserId, CancellationToken ct);

    // ── Central Support Coordination (§2.5) ──────────────────────────────────
    Task RequestCentralSupportAsync(Guid id, RequestCentralSupportRequest request, string requestingUserId, CancellationToken ct);

    // ── Comments ──────────────────────────────────────────────────────────────
    Task<TicketCommentDto> AddCommentAsync(Guid ticketId, CreateCommentRequest request, string authorUserId, CancellationToken ct);
    Task<IReadOnlyList<TicketCommentDto>> GetCommentsAsync(Guid ticketId, string currentUserId, CancellationToken ct);

    // ── Attachments ───────────────────────────────────────────────────────────
    Task<TicketAttachmentDto> AddAttachmentAsync(Guid ticketId, Stream fileStream, string fileName, string contentType, long fileSize, string uploadedByUserId, CancellationToken ct);
    Task<IReadOnlyList<TicketAttachmentDto>> GetAttachmentsAsync(Guid ticketId, CancellationToken ct);
    Task<(Stream Stream, string ContentType, string FileName)> DownloadAttachmentAsync(Guid attachmentId, CancellationToken ct);

    // ── Phase 4: Technician Assignment & Reassignment ─────────────────────────
    Task<TicketAssignmentDto> AssignTechnicianAsync(Guid ticketId, AssignTechnicianRequest request, string adminUserId, CancellationToken ct);
    Task<TicketAssignmentDto> ReassignTechnicianAsync(Guid ticketId, ReassignTechnicianRequest request, string adminUserId, CancellationToken ct);
    Task<IReadOnlyList<TicketAssignmentDto>> GetTicketAssignmentsAsync(Guid ticketId, CancellationToken ct);

    // ── Phase 5: Work Execution Lifecycle (Spec §13.9) ────────────────────────
    Task<TicketDetailsDto> StartWorkAsync(Guid ticketId, string technicianUserId, CancellationToken ct);
    Task<TicketDetailsDto> PlaceOnHoldAsync(Guid ticketId, HoldTicketRequest request, string technicianUserId, CancellationToken ct);
    Task<TicketDetailsDto> ResumeWorkAsync(Guid ticketId, string technicianUserId, CancellationToken ct);

    // ── Phase 5: Work Logs (Spec §13.9) ───────────────────────────────────────
    Task<WorkLogDto> AddWorkLogAsync(Guid ticketId, CreateWorkLogRequest request, string technicianUserId, CancellationToken ct);
    Task<IReadOnlyList<WorkLogDto>> GetWorkLogsAsync(Guid ticketId, CancellationToken ct);

    // ── Phase 5: Completion Submissions & Evidence Linking (Spec §13.9, §22.5) ─
    Task<TicketCompletionDto> SubmitCompletionAsync(Guid ticketId, SubmitCompletionRequest request, string technicianUserId, CancellationToken ct);
    Task<IReadOnlyList<TicketCompletionDto>> GetCompletionsAsync(Guid ticketId, CancellationToken ct);

    // ── Phase 5: Independent Verification & Return for Rework (Spec §13.9) ────
    Task<TicketCompletionDto> VerifyCompletionAsync(Guid ticketId, Guid completionId, VerifyCompletionRequest request, string adminUserId, CancellationToken ct);
    Task<TicketCompletionDto> ReturnForReworkAsync(Guid ticketId, Guid completionId, ReturnForReworkRequest request, string adminUserId, CancellationToken ct);
}
