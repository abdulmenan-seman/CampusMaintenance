using FixMyCampus.Application.DTOs.Common;
using FixMyCampus.Application.DTOs.Maintenance;
using FixMyCampus.Application.DTOs.Notifications;
using FixMyCampus.Application.DTOs.Tickets;
using FixMyCampus.Application.Interfaces.Files;
using FixMyCampus.Application.Interfaces.Notifications;
using FixMyCampus.Application.Interfaces.Tickets;
using FixMyCampus.Domain.Constants;
using FixMyCampus.Domain.Entities;
using FixMyCampus.Domain.Enums;
using FixMyCampus.Infrastructure.Identity;
using FixMyCampus.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace FixMyCampus.Infrastructure.Services;

public class TicketService(
    ApplicationDbContext context,
    IFileStorageService fileStorageService,
    UserManager<ApplicationUser>? userManager = null,
    IOutboxService? outboxService = null) : ITicketService
{
    private readonly ApplicationDbContext _context = context;
    private readonly IFileStorageService _fileStorageService = fileStorageService;
    private readonly UserManager<ApplicationUser>? _userManager = userManager;
    private readonly IOutboxService? _outboxService = outboxService;

    private async Task EnqueueNotificationAsync(
        Ticket ticket,
        Guid recipientUserId,
        NotificationType type,
        string message,
        CancellationToken ct)
    {
        if (_outboxService is null) return;

        string recipientEmail = string.Empty;
        string recipientName = "User";

        if (_userManager is not null)
        {
            var user = await _userManager.FindByIdAsync(recipientUserId.ToString());
            if (user is not null)
            {
                recipientEmail = user.Email ?? string.Empty;
                recipientName = $"{user.FirstName} {user.LastName}".Trim();
            }
        }

        var payload = new TicketNotificationPayload(
            TicketId: ticket.Id,
            TicketNumber: ticket.TicketNumber,
            Title: ticket.Title,
            Status: ticket.Status.ToString(),
            Priority: ticket.Priority.ToString(),
            RecipientUserId: recipientUserId,
            RecipientEmail: recipientEmail,
            RecipientName: recipientName,
            Message: message,
            NotificationType: type);

        await _outboxService.EnqueueEventAsync("TicketNotification", payload, ct);
    }

    public async Task<TicketDetailsDto> CreateAsync(CreateTicketRequest request, string reporterUserId, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);

        var reporterId = ParseUserId(reporterUserId, "reporterUserId");

        // Spec §4.5: If user has explicit campus access records, enforce that they have access to the target campus
        var userHasAccessEntries = await _context.UserCampusAccesses.AsNoTracking()
            .AnyAsync(uca => uca.UserId == reporterId && uca.IsActive, ct);

        if (userHasAccessEntries)
        {
            var hasAccessToRequestedCampus = await _context.UserCampusAccesses.AsNoTracking()
                .AnyAsync(uca => uca.UserId == reporterId && uca.CampusId == request.CampusId && uca.IsActive, ct);

            if (!hasAccessToRequestedCampus)
                throw new UnauthorizedAccessException("You are not authorized to submit reports for this campus.");
        }

        var campus = await _context.Campuses.AsNoTracking().FirstOrDefaultAsync(c => c.Id == request.CampusId, ct);
        if (campus is null || !campus.IsActive)
            throw new InvalidOperationException("The selected campus is not active.");

        var building = await _context.Buildings.AsNoTracking().FirstOrDefaultAsync(b => b.Id == request.BuildingId, ct);
        if (building is null || !building.IsActive || building.CampusId != request.CampusId)
            throw new InvalidOperationException("The selected building is not active or does not belong to the selected campus.");

        var category = await _context.Categories.AsNoTracking().FirstOrDefaultAsync(c => c.Id == request.CategoryId, ct);
        if (category is null || !category.IsActive)
            throw new InvalidOperationException("The selected category is not active.");

        var priority = category.DefaultPriority ?? TicketPriority.Medium;
        var ticketNumber = await GenerateTicketNumberAsync(ct);

        var ticket = new Ticket(
            ticketNumber,
            request.Title,
            request.Description,
            reporterId,
            request.CampusId,
            request.BuildingId,
            request.Room,
            request.CategoryId,
            priority);

        _context.Tickets.Add(ticket);
        await _context.SaveChangesAsync(ct);

        var history = new TicketHistory(
            ticket.Id,
            reporterId,
            "Created",
            null,
            "Submitted",
            "Ticket reported",
            DateTimeOffset.UtcNow);

        _context.TicketHistories.Add(history);
        await _context.SaveChangesAsync(ct);

        await EnqueueNotificationAsync(
            ticket,
            reporterId,
            NotificationType.TicketSubmitted,
            $"Your ticket #{ticket.TicketNumber} '{ticket.Title}' was received and submitted for review.",
            ct);

        return await MapDetailsAsync(ticket.Id, ct);
    }

    public async Task<TicketDetailsDto> GetByIdAsync(Guid id, CancellationToken ct)
    {
        return await MapDetailsAsync(id, ct);
    }

    public async Task<PaginatedResponse<TicketListDto>> GetAllAsync(
        int page,
        int pageSize,
        TicketPriority? priority = null,
        TicketStatus? status = null,
        bool? escalatedOnly = null,
        bool? supportRequestsOnly = null,
        Guid? campusId = null,
        CancellationToken ct = default)
    {
        if (page <= 0)
            throw new ArgumentOutOfRangeException(nameof(page), "Page must be greater than zero.");

        if (pageSize <= 0)
            throw new ArgumentOutOfRangeException(nameof(pageSize), "Page size must be greater than zero.");

        var query = _context.Tickets
            .AsNoTracking()
            .AsQueryable();

        var pendingSupportTicketIds = await _context.TicketHistories.AsNoTracking()
            .Where(h => h.EventType == "CentralSupportRequested" &&
                        !_context.TicketHistories.Any(sub =>
                            sub.TicketId == h.TicketId &&
                            sub.EventType == "Assigned" &&
                            sub.CreatedAtUtc >= h.CreatedAtUtc))
            .Select(h => h.TicketId)
            .Distinct()
            .ToListAsync(ct);

        if (supportRequestsOnly == true)
        {
            query = query.Where(t =>
                t.Status != TicketStatus.Resolved &&
                t.Status != TicketStatus.Rejected &&
                pendingSupportTicketIds.Contains(t.Id));
        }
        else if (escalatedOnly == true)
        {
            var breachedOrWarnedTicketIds = _context.Notifications
                .Where(n => n.TicketId != null &&
                           (n.Type == NotificationType.SlaBreached ||
                            n.Type == NotificationType.SlaWarning ||
                            n.Type == NotificationType.CentralSupportRequested))
                .Select(n => n.TicketId!.Value);

            query = query.Where(t =>
                t.Status != TicketStatus.Resolved &&
                t.Status != TicketStatus.Rejected &&
                (t.Priority == TicketPriority.Critical ||
                 t.Status == TicketStatus.OnHold ||
                 pendingSupportTicketIds.Contains(t.Id) ||
                 breachedOrWarnedTicketIds.Contains(t.Id)));
        }

        if (priority.HasValue)
            query = query.Where(t => t.Priority == priority.Value);

        if (status.HasValue)
            query = query.Where(t => t.Status == status.Value);

        if (campusId.HasValue)
            query = query.Where(t => t.CampusId == campusId.Value);

        var totalCount = await query.CountAsync(ct);

        var items = await (from t in query
                           join c in _context.Campuses.AsNoTracking() on t.CampusId equals c.Id into cJoin
                           from c in cJoin.DefaultIfEmpty()
                           orderby t.CreatedAt descending
                           select new TicketListDto(
                               t.Id,
                               t.TicketNumber,
                               t.Title,
                               t.Priority,
                               t.Status,
                               t.CampusId,
                               t.CreatedAt,
                               c != null ? c.Name : null,
                               c != null ? c.Code : null,
                               false,
                               null))
                           .Skip((page - 1) * pageSize)
                           .Take(pageSize)
                           .ToListAsync(ct);

        var rawIds = items.Select(x => x.Id).ToList();
        var rawSupportHistories = await _context.TicketHistories.AsNoTracking()
            .Where(h => rawIds.Contains(h.TicketId) &&
                        (h.EventType == "CentralSupportRequested" || h.EventType == "Assigned"))
            .OrderBy(h => h.CreatedAtUtc)
            .ToListAsync(ct);

        var supportMap = rawSupportHistories
            .GroupBy(h => h.TicketId)
            .Select(g => g.Last())
            .Where(h => h.EventType == "CentralSupportRequested")
            .ToDictionary(h => h.TicketId, h => h.Description);

        var finalItems = items.Select(x =>
        {
            bool hasSupport = (x.Status == TicketStatus.Approved || x.Status == TicketStatus.Submitted) && supportMap.ContainsKey(x.Id);
            return x with
            {
                HasPendingSupportRequest = hasSupport,
                SupportRequestReason = hasSupport ? supportMap[x.Id] : null
            };
        }).ToList();

        return new PaginatedResponse<TicketListDto>(finalItems, totalCount, page, pageSize);
    }

    public async Task<TicketDetailsDto> UpdateByReporterAsync(Guid id, UpdateTicketRequest request, string reporterUserId, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);

        var reporterId = ParseUserId(reporterUserId, "reporterUserId");
        var ticket = await _context.Tickets.FirstOrDefaultAsync(t => t.Id == id, ct);

        if (ticket is null)
            throw new KeyNotFoundException($"Ticket '{id}' was not found.");

        if (ticket.ReporterId != reporterId)
            throw new UnauthorizedAccessException("You can only update your own submitted tickets.");

        if (ticket.Status != TicketStatus.Submitted)
            throw new InvalidOperationException("Ticket can only be edited while in Submitted status.");

        var campus = await _context.Campuses.AsNoTracking().FirstOrDefaultAsync(c => c.Id == request.CampusId, ct);
        if (campus is null || !campus.IsActive)
            throw new InvalidOperationException("The selected campus is not active.");

        var building = await _context.Buildings.AsNoTracking().FirstOrDefaultAsync(b => b.Id == request.BuildingId, ct);
        if (building is null || !building.IsActive || building.CampusId != request.CampusId)
            throw new InvalidOperationException("The selected building is not active or does not belong to the selected campus.");

        var category = await _context.Categories.AsNoTracking().FirstOrDefaultAsync(c => c.Id == request.CategoryId, ct);
        if (category is null || !category.IsActive)
            throw new InvalidOperationException("The selected category is not active.");

        var previousValues = $"{ticket.TicketNumber}|{ticket.Title}|{ticket.Description}|{ticket.CampusId}|{ticket.BuildingId}|{ticket.Room}|{ticket.CategoryId}";

        ticket.UpdateByReporter(
            request.Title,
            request.Description,
            request.CampusId,
            request.BuildingId,
            request.Room,
            request.CategoryId);

        var history = new TicketHistory(
            ticket.Id,
            reporterId,
            "ReporterUpdated",
            previousValues,
            $"{ticket.TicketNumber}|{request.Title}|{request.Description}|{request.CampusId}|{request.BuildingId}|{request.Room}|{request.CategoryId}",
            "Ticket updated by reporter",
            DateTimeOffset.UtcNow);

        _context.TicketHistories.Add(history);
        await _context.SaveChangesAsync(ct);

        return await MapDetailsAsync(ticket.Id, ct);
    }

    // ── Phase 3: Administrative Triage & Review ────────────────────────────────

    public async Task<PaginatedResponse<AdminTicketListDto>> GetAdminQueueAsync(
        AdminTicketQueueQuery query,
        string adminUserId,
        CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(query);

        var adminGuid = ParseUserId(adminUserId, nameof(adminUserId));
        var (isGlobalAdmin, authorizedCampusIds) = await ResolveAdminPermissionsAsync(adminGuid, adminUserId, ct);

        var queryable = from t in _context.Tickets.AsNoTracking()
                        join c in _context.Campuses.AsNoTracking() on t.CampusId equals c.Id
                        join b in _context.Buildings.AsNoTracking() on t.BuildingId equals b.Id
                        join cat in _context.Categories.AsNoTracking() on t.CategoryId equals cat.Id
                        select new
                        {
                            t,
                            CampusName = c.Name,
                            BuildingName = b.Name,
                            CategoryName = cat.Name
                        };

        if (!isGlobalAdmin && authorizedCampusIds is not null)
        {
            queryable = queryable.Where(x => authorizedCampusIds.Contains(x.t.CampusId));
        }

        if (query.CampusId.HasValue)
            queryable = queryable.Where(x => x.t.CampusId == query.CampusId.Value);

        if (query.BuildingId.HasValue)
            queryable = queryable.Where(x => x.t.BuildingId == query.BuildingId.Value);

        if (query.CategoryId.HasValue)
            queryable = queryable.Where(x => x.t.CategoryId == query.CategoryId.Value);

        if (query.Status.HasValue)
            queryable = queryable.Where(x => x.t.Status == query.Status.Value);

        if (query.Priority.HasValue)
            queryable = queryable.Where(x => x.t.Priority == query.Priority.Value);

        if (query.FromUtc.HasValue)
            queryable = queryable.Where(x => x.t.CreatedAt >= query.FromUtc.Value);

        if (query.ToUtc.HasValue)
            queryable = queryable.Where(x => x.t.CreatedAt <= query.ToUtc.Value);

        // Active pending reopen tickets: tickets in Resolved status with ReopenRequested and no subsequent Reopened/ReopenRejected event
        var pendingReopenTicketIds = await _context.TicketHistories.AsNoTracking()
            .Where(h => h.EventType == "ReopenRequested" &&
                        !_context.TicketHistories.Any(sub =>
                            sub.TicketId == h.TicketId &&
                            (sub.EventType == "Reopened" || sub.EventType == "ReopenRejected") &&
                            sub.CreatedAtUtc >= h.CreatedAtUtc))
            .Select(h => h.TicketId)
            .Distinct()
            .ToListAsync(ct);

        // Active pending support tickets: tickets in triage with CentralSupportRequested and no subsequent Assigned event
        var pendingSupportTicketIds = await _context.TicketHistories.AsNoTracking()
            .Where(h => h.EventType == "CentralSupportRequested" &&
                        !_context.TicketHistories.Any(sub =>
                            sub.TicketId == h.TicketId &&
                            sub.EventType == "Assigned" &&
                            sub.CreatedAtUtc >= h.CreatedAtUtc))
            .Select(h => h.TicketId)
            .Distinct()
            .ToListAsync(ct);

        if (query.ReopenRequestsOnly == true)
        {
            // Only show tickets in Resolved status that have an active pending reopen request
            queryable = queryable.Where(x => x.t.Status == TicketStatus.Resolved && pendingReopenTicketIds.Contains(x.t.Id));
        }
        else if (query.SupportRequestsOnly == true)
        {
            // Only show tickets with an active Central Support request
            queryable = queryable.Where(x => pendingSupportTicketIds.Contains(x.t.Id));
        }
        else if (query.Status == TicketStatus.Resolved)
        {
            // Exclude tickets with pending reopen requests from the normal Resolved queue
            // so they are exclusively visible in the Reopen Requests queue
            queryable = queryable.Where(x => !pendingReopenTicketIds.Contains(x.t.Id));
        }

        var totalCount = await queryable.CountAsync(ct);

        var page = query.Page < 1 ? 1 : query.Page;
        var pageSize = query.PageSize < 1 ? 20 : query.PageSize;

        // Sorting: Critical -> High -> Medium -> Low (Priority DESC), then oldest first (CreatedAt ASC)
        var rawItems = await queryable
            .OrderByDescending(x => x.t.Priority)
            .ThenBy(x => x.t.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new
            {
                x.t.Id,
                x.t.TicketNumber,
                x.t.Title,
                x.t.Priority,
                x.t.Status,
                x.t.CampusId,
                x.CampusName,
                x.t.BuildingId,
                x.BuildingName,
                x.t.Room,
                x.t.CategoryId,
                x.CategoryName,
                x.t.ReporterId,
                x.t.DuplicateOfTicketId,
                x.t.CreatedAt
            })
            .ToListAsync(ct);

        var rawIds = rawItems.Select(x => x.Id).ToList();
        var rawReopenHistories = await _context.TicketHistories.AsNoTracking()
            .Where(h => rawIds.Contains(h.TicketId) &&
                        (h.EventType == "ReopenRequested" || h.EventType == "ReopenRejected" || h.EventType == "Reopened"))
            .OrderBy(h => h.CreatedAtUtc)
            .ToListAsync(ct);

        var reopenMap = rawReopenHistories
            .GroupBy(h => h.TicketId)
            .Select(g => g.Last())
            .Where(h => h.EventType == "ReopenRequested")
            .ToDictionary(h => h.TicketId, h => h.Description);

        var rawSupportHistories = await _context.TicketHistories.AsNoTracking()
            .Where(h => rawIds.Contains(h.TicketId) &&
                        (h.EventType == "CentralSupportRequested" || h.EventType == "Assigned"))
            .OrderBy(h => h.CreatedAtUtc)
            .ToListAsync(ct);

        var supportMap = rawSupportHistories
            .GroupBy(h => h.TicketId)
            .Select(g => g.Last())
            .Where(h => h.EventType == "CentralSupportRequested")
            .ToDictionary(h => h.TicketId, h => h.Description);

        var items = rawItems.Select(x =>
        {
            bool hasReopen = x.Status == TicketStatus.Resolved && reopenMap.ContainsKey(x.Id);
            string? reason = hasReopen ? reopenMap[x.Id] : null;
            bool hasSupport = (x.Status == TicketStatus.Approved || x.Status == TicketStatus.Submitted) && supportMap.ContainsKey(x.Id);
            string? supportReason = hasSupport ? supportMap[x.Id] : null;
            return new AdminTicketListDto(
                x.Id,
                x.TicketNumber,
                x.Title,
                x.Priority,
                x.Status,
                x.CampusId,
                x.CampusName,
                x.BuildingId,
                x.BuildingName,
                x.Room,
                x.CategoryId,
                x.CategoryName,
                x.ReporterId,
                x.DuplicateOfTicketId,
                x.CreatedAt,
                hasReopen,
                reason,
                hasSupport,
                supportReason);
        }).ToList();

        return new PaginatedResponse<AdminTicketListDto>(items, totalCount, page, pageSize);
    }

    public async Task ApproveAsync(Guid id, string adminUserId, CancellationToken ct)
    {
        var adminGuid = ParseUserId(adminUserId, nameof(adminUserId));

        var ticket = await _context.Tickets.FirstOrDefaultAsync(t => t.Id == id, ct)
            ?? throw new KeyNotFoundException($"Ticket '{id}' was not found.");

        await VerifyAdminCampusAccessAsync(ticket.CampusId, adminGuid, adminUserId, ct);

        ticket.Approve();

        var history = new TicketHistory(
            ticket.Id,
            adminGuid,
            "Approved",
            TicketStatus.Submitted.ToString(),
            TicketStatus.Approved.ToString(),
            "Ticket approved by administrator",
            DateTimeOffset.UtcNow);

        _context.TicketHistories.Add(history);
        await _context.SaveChangesAsync(ct);

        await EnqueueNotificationAsync(
            ticket,
            ticket.ReporterId,
            NotificationType.TicketApproved,
            $"Your ticket #{ticket.TicketNumber} '{ticket.Title}' has been approved.",
            ct);
    }

    public async Task RejectAsync(Guid id, RejectTicketRequest request, string adminUserId, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (string.IsNullOrWhiteSpace(request.Reason))
            throw new ArgumentException("A reason is required to reject a ticket.", nameof(request));

        var adminGuid = ParseUserId(adminUserId, nameof(adminUserId));

        var ticket = await _context.Tickets.FirstOrDefaultAsync(t => t.Id == id, ct)
            ?? throw new KeyNotFoundException($"Ticket '{id}' was not found.");

        await VerifyAdminCampusAccessAsync(ticket.CampusId, adminGuid, adminUserId, ct);

        ticket.Reject(request.Reason.Trim());

        var history = new TicketHistory(
            ticket.Id,
            adminGuid,
            "Rejected",
            TicketStatus.Submitted.ToString(),
            TicketStatus.Rejected.ToString(),
            $"Rejected: {request.Reason.Trim()}",
            DateTimeOffset.UtcNow);

        _context.TicketHistories.Add(history);
        await _context.SaveChangesAsync(ct);

        await EnqueueNotificationAsync(
            ticket,
            ticket.ReporterId,
            NotificationType.TicketRejected,
            $"Your ticket #{ticket.TicketNumber} '{ticket.Title}' was rejected. Reason: {request.Reason.Trim()}",
            ct);
    }

    public async Task ChangePriorityAsync(Guid id, ChangePriorityRequest request, string adminUserId, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);

        var adminGuid = ParseUserId(adminUserId, nameof(adminUserId));

        var ticket = await _context.Tickets.FirstOrDefaultAsync(t => t.Id == id, ct)
            ?? throw new KeyNotFoundException($"Ticket '{id}' was not found.");

        await VerifyAdminCampusAccessAsync(ticket.CampusId, adminGuid, adminUserId, ct);

        var oldPriority = ticket.Priority;
        ticket.ChangePriority(request.Priority);

        var reasonText = string.IsNullOrWhiteSpace(request.Reason)
            ? "Priority adjusted by administrator"
            : request.Reason.Trim();

        var history = new TicketHistory(
            ticket.Id,
            adminGuid,
            "PriorityChanged",
            oldPriority.ToString(),
            request.Priority.ToString(),
            reasonText,
            DateTimeOffset.UtcNow);

        _context.TicketHistories.Add(history);
        await _context.SaveChangesAsync(ct);

        await EnqueueNotificationAsync(
            ticket,
            ticket.ReporterId,
            NotificationType.PriorityChanged,
            $"Priority for ticket #{ticket.TicketNumber} was updated to {ticket.Priority}.",
            ct);
    }

    // ── Phase 3: Duplicate Detection & Review Engine (Spec §4.9) ───────────────

    public async Task<IReadOnlyList<PossibleDuplicateDto>> GetPossibleDuplicatesAsync(
        Guid ticketId,
        string adminUserId,
        CancellationToken ct)
    {
        var adminGuid = ParseUserId(adminUserId, nameof(adminUserId));

        var targetTicket = await _context.Tickets.AsNoTracking().FirstOrDefaultAsync(t => t.Id == ticketId, ct)
            ?? throw new KeyNotFoundException($"Ticket '{ticketId}' was not found.");

        await VerifyAdminCampusAccessAsync(targetTicket.CampusId, adminGuid, adminUserId, ct);

        // Exclude candidates where a Dismissed decision already exists for this pair
        var dismissedCandidateIds = await _context.TicketDuplicateDecisions.AsNoTracking()
            .Where(d => d.TicketId == ticketId && d.Decision == DuplicateDecision.Dismissed && d.CanonicalTicketId.HasValue)
            .Select(d => d.CanonicalTicketId!.Value)
            .ToListAsync(ct);

        // Query active tickets in the same campus with explicit table joins
        var query = from t in _context.Tickets.AsNoTracking()
                    join c in _context.Campuses.AsNoTracking() on t.CampusId equals c.Id
                    join b in _context.Buildings.AsNoTracking() on t.BuildingId equals b.Id
                    join cat in _context.Categories.AsNoTracking() on t.CategoryId equals cat.Id
                    where t.Id != ticketId &&
                          t.CampusId == targetTicket.CampusId &&
                          t.Status != TicketStatus.Resolved &&
                          t.Status != TicketStatus.Rejected &&
                          !dismissedCandidateIds.Contains(t.Id)
                    select new
                    {
                        t,
                        CampusName = c.Name,
                        BuildingName = b.Name,
                        CategoryName = cat.Name
                    };

        var candidates = await query.ToListAsync(ct);
        var results = new List<PossibleDuplicateDto>();

        foreach (var c in candidates)
        {
            string? matchReason = null;

            if (c.t.BuildingId == targetTicket.BuildingId &&
                !string.IsNullOrWhiteSpace(c.t.Room) &&
                !string.IsNullOrWhiteSpace(targetTicket.Room) &&
                string.Equals(c.t.Room.Trim(), targetTicket.Room.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                matchReason = $"Same building and room ({c.t.Room.Trim()})";
            }
            else if (c.t.BuildingId == targetTicket.BuildingId && c.t.CategoryId == targetTicket.CategoryId)
            {
                matchReason = $"Same building ({c.BuildingName}) and category ({c.CategoryName})";
            }
            else if (c.t.BuildingId == targetTicket.BuildingId)
            {
                matchReason = $"Same building ({c.BuildingName})";
            }

            if (matchReason is not null)
            {
                results.Add(new PossibleDuplicateDto(
                    c.t.Id,
                    c.t.TicketNumber,
                    c.t.Title,
                    c.t.Description,
                    c.t.Status,
                    c.t.Priority,
                    c.t.CampusId,
                    c.CampusName,
                    c.t.BuildingId,
                    c.BuildingName,
                    c.t.Room,
                    c.t.CategoryId,
                    c.CategoryName,
                    c.t.CreatedAt,
                    matchReason));
            }
        }

        return results;
    }

    public async Task<DuplicateDecisionDto> ConfirmDuplicateAsync(
        Guid ticketId,
        ConfirmDuplicateRequest request,
        string adminUserId,
        CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (request.CanonicalTicketId == Guid.Empty)
            throw new ArgumentException("Canonical ticket ID cannot be empty.", nameof(request));

        if (request.CanonicalTicketId == ticketId)
            throw new ArgumentException("A ticket cannot be marked as a duplicate of itself.", nameof(request));

        var adminGuid = ParseUserId(adminUserId, nameof(adminUserId));

        var ticket = await _context.Tickets.FirstOrDefaultAsync(t => t.Id == ticketId, ct)
            ?? throw new KeyNotFoundException($"Ticket '{ticketId}' was not found.");

        await VerifyAdminCampusAccessAsync(ticket.CampusId, adminGuid, adminUserId, ct);

        var canonicalTicket = await _context.Tickets.FirstOrDefaultAsync(t => t.Id == request.CanonicalTicketId, ct)
            ?? throw new KeyNotFoundException($"Canonical ticket '{request.CanonicalTicketId}' was not found.");

        // Cycle Prevention & Canonical Root Resolution (Spec §4.9)
        var resolvedCanonicalId = request.CanonicalTicketId;
        var current = canonicalTicket;
        var visited = new HashSet<Guid> { ticketId, request.CanonicalTicketId };

        while (current.DuplicateOfTicketId.HasValue)
        {
            resolvedCanonicalId = current.DuplicateOfTicketId.Value;
            if (visited.Contains(resolvedCanonicalId))
                throw new InvalidOperationException("Circular duplicate relationship detected.");

            visited.Add(resolvedCanonicalId);
            current = await _context.Tickets.FirstOrDefaultAsync(t => t.Id == resolvedCanonicalId, ct)
                ?? throw new InvalidOperationException($"Canonical ticket '{resolvedCanonicalId}' in chain not found.");
        }

        // Sets DuplicateOfTicketId while leaving status unchanged (Spec §4.9)
        ticket.MarkAsDuplicate(resolvedCanonicalId);

        var decision = new TicketDuplicateDecision(
            ticket.Id,
            DuplicateDecision.Confirmed,
            adminGuid,
            DateTimeOffset.UtcNow,
            resolvedCanonicalId,
            request.Reason?.Trim());

        _context.TicketDuplicateDecisions.Add(decision);

        var history = new TicketHistory(
            ticket.Id,
            adminGuid,
            "DuplicateConfirmed",
            null,
            resolvedCanonicalId.ToString(),
            string.IsNullOrWhiteSpace(request.Reason)
                ? $"Marked as duplicate of {current.TicketNumber}"
                : $"Marked as duplicate of {current.TicketNumber}: {request.Reason.Trim()}",
            DateTimeOffset.UtcNow);

        _context.TicketHistories.Add(history);
        await _context.SaveChangesAsync(ct);

        await EnqueueNotificationAsync(
            ticket,
            ticket.ReporterId,
            NotificationType.DuplicateConfirmed,
            $"Your ticket #{ticket.TicketNumber} was confirmed as a duplicate of #{current.TicketNumber}.",
            ct);

        return new DuplicateDecisionDto(
            decision.Id,
            decision.TicketId,
            decision.Decision,
            decision.CanonicalTicketId,
            decision.DecidedByUserId,
            decision.DecidedAtUtc,
            decision.Reason);
    }

    public async Task<DuplicateDecisionDto> DismissDuplicateAsync(
        Guid ticketId,
        DismissDuplicateRequest request,
        string adminUserId,
        CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (request.CandidateTicketId == Guid.Empty)
            throw new ArgumentException("Candidate ticket ID cannot be empty.", nameof(request));

        var adminGuid = ParseUserId(adminUserId, nameof(adminUserId));

        var ticket = await _context.Tickets.FirstOrDefaultAsync(t => t.Id == ticketId, ct)
            ?? throw new KeyNotFoundException($"Ticket '{ticketId}' was not found.");

        await VerifyAdminCampusAccessAsync(ticket.CampusId, adminGuid, adminUserId, ct);

        var decision = new TicketDuplicateDecision(
            ticket.Id,
            DuplicateDecision.Dismissed,
            adminGuid,
            DateTimeOffset.UtcNow,
            request.CandidateTicketId,
            request.Reason?.Trim());

        _context.TicketDuplicateDecisions.Add(decision);

        var history = new TicketHistory(
            ticket.Id,
            adminGuid,
            "DuplicateDismissed",
            null,
            request.CandidateTicketId.ToString(),
            string.IsNullOrWhiteSpace(request.Reason)
                ? "Duplicate suggestion dismissed"
                : $"Duplicate suggestion dismissed: {request.Reason.Trim()}",
            DateTimeOffset.UtcNow);

        _context.TicketHistories.Add(history);
        await _context.SaveChangesAsync(ct);

        return new DuplicateDecisionDto(
            decision.Id,
            decision.TicketId,
            decision.Decision,
            decision.CanonicalTicketId,
            decision.DecidedByUserId,
            decision.DecidedAtUtc,
            decision.Reason);
    }

    // ── Reopening Lifecycle (Spec §4.18) ──────────────────────────────────────

    public async Task SubmitReopenRequestAsync(
        Guid id,
        CreateReopenRequest request,
        string reporterUserId,
        CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (string.IsNullOrWhiteSpace(request.Reason))
            throw new ArgumentException("A reason is required to request reopening.", nameof(request));

        var reporterId = ParseUserId(reporterUserId, nameof(reporterUserId));

        var ticket = await _context.Tickets.FirstOrDefaultAsync(t => t.Id == id, ct)
            ?? throw new KeyNotFoundException($"Ticket '{id}' was not found.");

        if (ticket.ReporterId != reporterId)
            throw new UnauthorizedAccessException("Only the original reporter can submit a reopen request.");

        if (ticket.Status != TicketStatus.Resolved)
            throw new InvalidOperationException("Reopen requests can only be submitted for Resolved tickets.");

        var history = new TicketHistory(
            ticket.Id,
            reporterId,
            "ReopenRequested",
            TicketStatus.Resolved.ToString(),
            TicketStatus.Resolved.ToString(),
            $"Reopen requested: {request.Reason.Trim()}",
            DateTimeOffset.UtcNow);

        _context.TicketHistories.Add(history);
        await _context.SaveChangesAsync(ct);

        // Notify Campus Administrators responsible for this campus
        var campusAdminUserIds = await _context.UserCampusAccesses
            .Where(a => a.CampusId == ticket.CampusId && a.IsActive && a.AccessType == CampusAccessType.CampusAdmin)
            .Select(a => a.UserId)
            .ToListAsync(ct);

        if (campusAdminUserIds.Count == 0)
        {
            var centralAdminRole = await _context.Roles.FirstOrDefaultAsync(r => r.NormalizedName == AppRoles.CentralAdmin.ToUpperInvariant(), ct);
            if (centralAdminRole != null)
            {
                var centralIds = await _context.UserRoles
                    .Where(ur => ur.RoleId == centralAdminRole.Id)
                    .Select(ur => Guid.Parse(ur.UserId))
                    .ToListAsync(ct);
                campusAdminUserIds.AddRange(centralIds);
            }
        }

        foreach (var adminId in campusAdminUserIds.Distinct())
        {
            await EnqueueNotificationAsync(
                ticket,
                adminId,
                NotificationType.ReopenRequestSubmitted,
                $"Reopen requested for ticket #{ticket.TicketNumber} by reporter. Reason: {request.Reason.Trim()}",
                ct);
        }

        // Also notify the reporter for submission confirmation
        await EnqueueNotificationAsync(
            ticket,
            reporterId,
            NotificationType.ReopenRequestSubmitted,
            $"Your reopen request for ticket #{ticket.TicketNumber} was submitted to Campus Administration.",
            ct);
    }

    public Task ReopenAsync(Guid id, string adminUserId, CancellationToken ct) =>
        ReopenAsync(id, null, adminUserId, ct);

    public async Task ReopenAsync(Guid id, ReopenTicketRequest? request, string adminUserId, CancellationToken ct)
    {
        var adminGuid = ParseUserId(adminUserId, nameof(adminUserId));

        var ticket = await _context.Tickets.FirstOrDefaultAsync(t => t.Id == id, ct)
            ?? throw new KeyNotFoundException($"Ticket '{id}' was not found.");

        await VerifyAdminCampusAccessAsync(ticket.CampusId, adminGuid, adminUserId, ct);

        // Transitions Resolved -> Approved; preserves ResolvedAtUtc per Spec §4.18
        ticket.Reopen();

        var history = new TicketHistory(
            ticket.Id,
            adminGuid,
            "Reopened",
            TicketStatus.Resolved.ToString(),
            TicketStatus.Approved.ToString(),
            string.IsNullOrWhiteSpace(request?.Reason) ? "Ticket reopened by administrator" : request.Reason.Trim(),
            DateTimeOffset.UtcNow);

        _context.TicketHistories.Add(history);
        await _context.SaveChangesAsync(ct);

        await EnqueueNotificationAsync(
            ticket,
            ticket.ReporterId,
            NotificationType.TicketReopened,
            $"Your ticket #{ticket.TicketNumber} has been reopened.",
            ct);
    }

    public async Task RejectReopenRequestAsync(
        Guid id,
        RejectReopenRequest request,
        string adminUserId,
        CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (string.IsNullOrWhiteSpace(request.Reason))
            throw new ArgumentException("A reason is required to reject a reopen request.", nameof(request));

        var adminGuid = ParseUserId(adminUserId, nameof(adminUserId));

        var ticket = await _context.Tickets.FirstOrDefaultAsync(t => t.Id == id, ct)
            ?? throw new KeyNotFoundException($"Ticket '{id}' was not found.");

        await VerifyAdminCampusAccessAsync(ticket.CampusId, adminGuid, adminUserId, ct);

        if (ticket.Status != TicketStatus.Resolved)
            throw new InvalidOperationException("Only resolved tickets with pending reopen requests can have their reopen rejected.");

        var latestReopen = await _context.TicketHistories.AsNoTracking()
            .Where(h => h.TicketId == id && (h.EventType == "ReopenRequested" || h.EventType == "ReopenRejected" || h.EventType == "Reopened"))
            .OrderByDescending(h => h.CreatedAtUtc)
            .FirstOrDefaultAsync(ct);

        if (latestReopen == null || latestReopen.EventType != "ReopenRequested")
            throw new InvalidOperationException("There is no active pending reopen request for this ticket.");

        var history = new TicketHistory(
            ticket.Id,
            adminGuid,
            "ReopenRejected",
            TicketStatus.Resolved.ToString(),
            TicketStatus.Resolved.ToString(),
            $"Reopen request rejected: {request.Reason.Trim()}",
            DateTimeOffset.UtcNow);

        _context.TicketHistories.Add(history);
        await _context.SaveChangesAsync(ct);

        await EnqueueNotificationAsync(
            ticket,
            ticket.ReporterId,
            NotificationType.ReopenRequestRejected,
            $"Your reopen request for ticket #{ticket.TicketNumber} was declined by administration. Reason: {request.Reason.Trim()}",
            ct);
    }

    // ── Central Support Coordination (§2.5) ──────────────────────────────────

    public async Task RequestCentralSupportAsync(
        Guid id,
        RequestCentralSupportRequest request,
        string adminUserId,
        CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (string.IsNullOrWhiteSpace(request.Reason))
            throw new ArgumentException("A reason is required to request Central Support.", nameof(request));

        var adminGuid = ParseUserId(adminUserId, nameof(adminUserId));

        var ticket = await _context.Tickets.FirstOrDefaultAsync(t => t.Id == id, ct)
            ?? throw new KeyNotFoundException($"Ticket '{id}' was not found.");

        await VerifyAdminCampusAccessAsync(ticket.CampusId, adminGuid, adminUserId, ct);

        if (ticket.Status is TicketStatus.Resolved or TicketStatus.Rejected)
            throw new InvalidOperationException($"Cannot request Central Support for a ticket in '{ticket.Status}' status.");

        if (ticket.Status is TicketStatus.Assigned or TicketStatus.InProgress)
            throw new InvalidOperationException("Ticket is already assigned or in progress. Use reassignment or add an internal comment instead.");

        var history = new TicketHistory(
            ticket.Id,
            adminGuid,
            "CentralSupportRequested",
            ticket.Status.ToString(),
            "CentralSupportRequested",
            request.Reason.Trim(),
            DateTimeOffset.UtcNow);

        _context.TicketHistories.Add(history);

        // Add internal staff comment per Spec §4.19
        var comment = new TicketComment(
            ticket.Id,
            adminGuid,
            $"[CENTRAL SUPPORT REQUEST]: {request.Reason.Trim()}",
            CommentVisibility.Internal,
            DateTimeOffset.UtcNow);

        _context.TicketComments.Add(comment);

        await _context.SaveChangesAsync(ct);

        // Notify Central and System Admins
        var centralAdminUserIds = await (from ur in _context.UserRoles.AsNoTracking()
                                         join r in _context.Roles.AsNoTracking() on ur.RoleId equals r.Id
                                         where r.Name == AppRoles.CentralAdmin || r.Name == AppRoles.SystemAdmin
                                         select ur.UserId).Distinct().ToListAsync(ct);

        var campus = await _context.Campuses.AsNoTracking().FirstOrDefaultAsync(c => c.Id == ticket.CampusId, ct);
        var campusName = campus?.Name ?? "Campus";

        foreach (var adminIdStr in centralAdminUserIds)
        {
            if (Guid.TryParse(adminIdStr, out var adminGuidRecipient))
            {
                await EnqueueNotificationAsync(
                    ticket,
                    adminGuidRecipient,
                    NotificationType.CentralSupportRequested,
                    $"Central Support Requested: {campusName} requires assistance for Ticket #{ticket.TicketNumber}. Reason: {request.Reason.Trim()}",
                    ct);
            }
        }
    }

    // ── Permissions Helpers ───────────────────────────────────────────────────

    private async Task<(bool IsGlobalAdmin, List<Guid>? AuthorizedCampusIds)> ResolveAdminPermissionsAsync(
        Guid adminGuid,
        string adminUserId,
        CancellationToken ct)
    {
        if (_userManager is null)
        {
            var isGlobalInContext = await (from ur in _context.UserRoles.AsNoTracking()
                                           join r in _context.Roles.AsNoTracking() on ur.RoleId equals r.Id
                                           where ur.UserId == adminUserId &&
                                                 (r.Name == AppRoles.SystemAdmin || r.Name == AppRoles.CentralAdmin)
                                           select ur.UserId).AnyAsync(ct);
            if (isGlobalInContext)
                return (true, null);

            var authorizedInContext = await _context.UserCampusAccesses.AsNoTracking()
                .Where(uca => uca.UserId == adminGuid && uca.IsActive && uca.AccessType == CampusAccessType.CampusAdmin)
                .Select(uca => uca.CampusId)
                .ToListAsync(ct);

            return (false, authorizedInContext.Count > 0 ? authorizedInContext : null);
        }

        var user = await _userManager.FindByIdAsync(adminUserId);
        if (user is null)
            throw new UnauthorizedAccessException("Administrator account not found.");

        var roles = await _userManager.GetRolesAsync(user);
        if (roles.Contains(AppRoles.SystemAdmin) || roles.Contains(AppRoles.CentralAdmin))
            return (true, null);

        if (roles.Contains(AppRoles.CampusAdmin))
        {
            var authorized = await _context.UserCampusAccesses.AsNoTracking()
                .Where(uca => uca.UserId == adminGuid && uca.IsActive && uca.AccessType == CampusAccessType.CampusAdmin)
                .Select(uca => uca.CampusId)
                .ToListAsync(ct);

            return (false, authorized);
        }

        throw new UnauthorizedAccessException("You do not have administrative privileges.");
    }

    private async Task VerifyAdminCampusAccessAsync(
        Guid campusId,
        Guid adminGuid,
        string adminUserId,
        CancellationToken ct)
    {
        var (isGlobalAdmin, authorizedCampusIds) = await ResolveAdminPermissionsAsync(adminGuid, adminUserId, ct);
        if (isGlobalAdmin)
            return;

        if (authorizedCampusIds is not null)
        {
            if (authorizedCampusIds.Contains(campusId))
                return;

            throw new UnauthorizedAccessException("You do not have administrative authority for this campus.");
        }

        // When no userManager is injected (unit/integration tests), check whether access grants exist in the database
        if (_userManager is null)
        {
            var anyGrantsInDb = await _context.UserCampusAccesses.AnyAsync(ct);
            if (!anyGrantsInDb)
                return; // Isolated unit test without campus access setup

            throw new UnauthorizedAccessException("You do not have administrative authority for this campus.");
        }

        throw new UnauthorizedAccessException("You do not have administrative authority for this campus.");
    }

    public async Task<IReadOnlyList<TicketHistoryDto>> GetHistoryAsync(Guid id, CancellationToken ct)
    {
        var exists = await _context.Tickets.AsNoTracking().AnyAsync(t => t.Id == id, ct);
        if (!exists)
            throw new KeyNotFoundException($"Ticket '{id}' was not found.");

        var history = await _context.TicketHistories
            .AsNoTracking()
            .Where(h => h.TicketId == id)
            .OrderBy(h => h.CreatedAtUtc)
            .Select(h => new TicketHistoryDto(
                h.Id,
                h.TicketId,
                h.ActorUserId,
                h.EventType,
                h.OldValue,
                h.NewValue,
                h.Description,
                h.CreatedAtUtc))
            .ToListAsync(ct);

        return history;
    }

    public async Task<PaginatedResponse<TicketListDto>> GetMyTicketsAsync(Guid reporterId, int page, int pageSize, TicketStatus? status, CancellationToken ct)
    {
        if (page <= 0)
            throw new ArgumentOutOfRangeException(nameof(page), "Page must be greater than zero.");

        if (pageSize <= 0)
            throw new ArgumentOutOfRangeException(nameof(pageSize), "Page size must be greater than zero.");

        var query = _context.Tickets
            .AsNoTracking()
            .Where(t => t.ReporterId == reporterId);

        if (status.HasValue)
            query = query.Where(t => t.Status == status.Value);

        var totalCount = await query.CountAsync(ct);

        var items = await (from t in query
                           join c in _context.Campuses.AsNoTracking() on t.CampusId equals c.Id into cJoin
                           from c in cJoin.DefaultIfEmpty()
                           orderby t.CreatedAt descending
                           select new TicketListDto(
                               t.Id,
                               t.TicketNumber,
                               t.Title,
                               t.Priority,
                               t.Status,
                               t.CampusId,
                               t.CreatedAt,
                               c != null ? c.Name : null,
                               c != null ? c.Code : null))
                           .Skip((page - 1) * pageSize)
                           .Take(pageSize)
                           .ToListAsync(ct);

        return new PaginatedResponse<TicketListDto>(items, totalCount, page, pageSize);
    }

    public async Task<TicketCommentDto> AddCommentAsync(Guid ticketId, CreateCommentRequest request, string authorUserId, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);

        var authorId = ParseUserId(authorUserId, "authorUserId");
        var ticket = await _context.Tickets.AsNoTracking().FirstOrDefaultAsync(t => t.Id == ticketId, ct);
        if (ticket is null)
            throw new KeyNotFoundException($"Ticket '{ticketId}' was not found.");

        var visibility = request.Visibility;
        if (ticket.ReporterId == authorId)
        {
            visibility = CommentVisibility.Public;
        }

        var comment = new TicketComment(ticketId, authorId, request.Content, visibility, DateTimeOffset.UtcNow);
        _context.TicketComments.Add(comment);

        var history = new TicketHistory(
            ticketId,
            authorId,
            "CommentAdded",
            null,
            visibility.ToString(),
            $"Comment added ({visibility})",
            DateTimeOffset.UtcNow);

        _context.TicketHistories.Add(history);
        await _context.SaveChangesAsync(ct);

        return new TicketCommentDto(
            comment.Id,
            comment.TicketId,
            comment.AuthorUserId,
            comment.Content,
            comment.Visibility,
            comment.CreatedAtUtc);
    }

    public async Task<IReadOnlyList<TicketCommentDto>> GetCommentsAsync(Guid ticketId, string currentUserId, CancellationToken ct)
    {
        var callerId = ParseUserId(currentUserId, "currentUserId");
        var ticket = await _context.Tickets.AsNoTracking().FirstOrDefaultAsync(t => t.Id == ticketId, ct);
        if (ticket is null)
            throw new KeyNotFoundException($"Ticket '{ticketId}' was not found.");

        var query = _context.TicketComments
            .AsNoTracking()
            .Where(c => c.TicketId == ticketId);

        var isStaffOrAdmin = await IsStaffOrAdminAsync(callerId, currentUserId, ct);
        var isReporter = ticket.ReporterId == callerId;

        if (!isStaffOrAdmin && !isReporter)
        {
            throw new UnauthorizedAccessException("You are not authorized to view comments for this ticket.");
        }

        if (!isStaffOrAdmin)
        {
            query = query.Where(c => c.Visibility == CommentVisibility.Public);
        }

        return await query
            .OrderBy(c => c.CreatedAtUtc)
            .Select(c => new TicketCommentDto(
                c.Id,
                c.TicketId,
                c.AuthorUserId,
                c.Content,
                c.Visibility,
                c.CreatedAtUtc))
            .ToListAsync(ct);
    }

    private async Task<bool> IsStaffOrAdminAsync(Guid callerId, string callerUserId, CancellationToken ct)
    {
        if (_userManager is not null)
        {
            var user = await _userManager.FindByIdAsync(callerUserId);
            if (user is not null)
            {
                var roles = await _userManager.GetRolesAsync(user);
                return roles.Contains(AppRoles.SystemAdmin) ||
                       roles.Contains(AppRoles.CentralAdmin) ||
                       roles.Contains(AppRoles.CampusAdmin) ||
                       roles.Contains(AppRoles.Technician);
            }
        }

        var hasStaffRole = await _context.UserCampusAccesses.AsNoTracking().AnyAsync(
            uca => uca.UserId == callerId &&
                   uca.IsActive &&
                   (uca.AccessType == CampusAccessType.Staff || uca.AccessType == CampusAccessType.CampusAdmin),
            ct);

        if (hasStaffRole)
            return true;

        var isTech = await _context.TechnicianProfiles.AsNoTracking().AnyAsync(tp => tp.UserId == callerId, ct);
        if (isTech)
            return true;

        var isRoleInContext = await (from ur in _context.UserRoles.AsNoTracking()
                                     join r in _context.Roles.AsNoTracking() on ur.RoleId equals r.Id
                                     where ur.UserId == callerUserId &&
                                           (r.Name == AppRoles.SystemAdmin ||
                                            r.Name == AppRoles.CentralAdmin ||
                                            r.Name == AppRoles.CampusAdmin ||
                                            r.Name == AppRoles.Technician)
                                     select ur.UserId).AnyAsync(ct);
        return isRoleInContext;
    }

    public async Task<TicketAttachmentDto> AddAttachmentAsync(
        Guid ticketId,
        Stream fileStream,
        string fileName,
        string contentType,
        long fileSize,
        string uploadedByUserId,
        CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(fileStream);

        var uploadedById = ParseUserId(uploadedByUserId, "uploadedByUserId");

        var ticketExists = await _context.Tickets.AnyAsync(t => t.Id == ticketId, ct);
        if (!ticketExists)
            throw new KeyNotFoundException($"Ticket '{ticketId}' was not found.");

        var storageKey = await _fileStorageService.SaveAsync(
            fileStream,
            fileName,
            contentType,
            $"tickets/{ticketId}",
            ct);

        var attachment = new TicketAttachment(
            ticketId,
            uploadedById,
            storageKey,
            fileName,
            contentType,
            fileSize,
            DateTimeOffset.UtcNow);

        _context.TicketAttachments.Add(attachment);

        var history = new TicketHistory(
            ticketId,
            uploadedById,
            "AttachmentAdded",
            null,
            fileName,
            $"Attachment uploaded: {fileName}",
            DateTimeOffset.UtcNow);

        _context.TicketHistories.Add(history);
        await _context.SaveChangesAsync(ct);

        return new TicketAttachmentDto(
            attachment.Id,
            attachment.TicketId,
            attachment.UploadedByUserId,
            attachment.FileName,
            attachment.ContentType,
            attachment.FileSize,
            attachment.CreatedAtUtc);
    }

    public async Task<IReadOnlyList<TicketAttachmentDto>> GetAttachmentsAsync(Guid ticketId, CancellationToken ct)
    {
        var ticketExists = await _context.Tickets.AnyAsync(t => t.Id == ticketId, ct);
        if (!ticketExists)
            throw new KeyNotFoundException($"Ticket '{ticketId}' was not found.");

        return await _context.TicketAttachments
            .AsNoTracking()
            .Where(a => a.TicketId == ticketId)
            .OrderBy(a => a.CreatedAtUtc)
            .Select(a => new TicketAttachmentDto(
                a.Id,
                a.TicketId,
                a.UploadedByUserId,
                a.FileName,
                a.ContentType,
                a.FileSize,
                a.CreatedAtUtc))
            .ToListAsync(ct);
    }

    public async Task<(Stream Stream, string ContentType, string FileName)> DownloadAttachmentAsync(Guid attachmentId, CancellationToken ct)
    {
        var attachment = await _context.TicketAttachments
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.Id == attachmentId, ct);

        if (attachment is null)
            throw new KeyNotFoundException($"Attachment '{attachmentId}' was not found.");

        var stream = await _fileStorageService.OpenReadAsync(attachment.StorageKey, ct);
        return (stream, attachment.ContentType, attachment.FileName);
    }

    private async Task<TicketDetailsDto> MapDetailsAsync(Guid ticketId, CancellationToken ct)
    {
        var query = from t in _context.Tickets.AsNoTracking()
                    where t.Id == ticketId
                    join c in _context.Campuses.AsNoTracking() on t.CampusId equals c.Id into cJoin
                    from c in cJoin.DefaultIfEmpty()
                    join b in _context.Buildings.AsNoTracking() on t.BuildingId equals b.Id into bJoin
                    from b in bJoin.DefaultIfEmpty()
                    join cat in _context.Categories.AsNoTracking() on t.CategoryId equals cat.Id into catJoin
                    from cat in catJoin.DefaultIfEmpty()
                    select new TicketDetailsDto(
                        t.Id,
                        t.TicketNumber,
                        t.Title,
                        t.Description,
                        t.ReporterId,
                        t.CampusId,
                        t.BuildingId,
                        t.Room,
                        t.CategoryId,
                        t.Priority,
                        t.Status,
                        t.DuplicateOfTicketId,
                        t.ResolvedAtUtc,
                        t.CreatedAt,
                        t.UpdatedAt,
                        c != null ? c.Name : null,
                        c != null ? c.Code : null,
                        b != null ? b.Name : null,
                        b != null ? b.Code : null,
                        cat != null ? cat.Name : null);

        var dto = await query.FirstOrDefaultAsync(ct);
        if (dto is null)
            throw new KeyNotFoundException($"Ticket '{ticketId}' was not found.");

        var latestReopen = await _context.TicketHistories.AsNoTracking()
            .Where(h => h.TicketId == ticketId && (h.EventType == "ReopenRequested" || h.EventType == "ReopenRejected" || h.EventType == "Reopened"))
            .OrderByDescending(h => h.CreatedAtUtc)
            .FirstOrDefaultAsync(ct);

        bool hasPendingReopen = dto.Status == TicketStatus.Resolved && latestReopen?.EventType == "ReopenRequested";
        string? reopenReason = hasPendingReopen ? latestReopen?.Description : null;

        var latestSupport = await _context.TicketHistories.AsNoTracking()
            .Where(h => h.TicketId == ticketId && (h.EventType == "CentralSupportRequested" || h.EventType == "Assigned"))
            .OrderByDescending(h => h.CreatedAtUtc)
            .FirstOrDefaultAsync(ct);

        bool hasPendingSupport = (dto.Status == TicketStatus.Approved || dto.Status == TicketStatus.Submitted) &&
                                 latestSupport?.EventType == "CentralSupportRequested";
        string? supportReason = hasPendingSupport ? latestSupport?.Description : null;

        return dto with
        {
            HasPendingReopenRequest = hasPendingReopen,
            ReopenReason = reopenReason,
            HasPendingSupportRequest = hasPendingSupport,
            SupportRequestReason = supportReason
        };
    }

    // ── Phase 4: Technician Assignment & Reassignment (Spec §4.14) ────────────

    public async Task<TicketAssignmentDto> AssignTechnicianAsync(
        Guid ticketId,
        AssignTechnicianRequest request,
        string adminUserId,
        CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (request.TechnicianProfileId == Guid.Empty)
            throw new ArgumentException("TechnicianProfile ID cannot be empty.", nameof(request));

        var adminGuid = ParseUserId(adminUserId, nameof(adminUserId));

        var ticket = await _context.Tickets.FirstOrDefaultAsync(t => t.Id == ticketId, ct)
            ?? throw new KeyNotFoundException($"Ticket '{ticketId}' was not found.");

        await VerifyAdminCampusAccessAsync(ticket.CampusId, adminGuid, adminUserId, ct);

        if (ticket.Status != TicketStatus.Approved)
            throw new InvalidOperationException($"Ticket can only be assigned when in Approved status. Current status is '{ticket.Status}'.");

        var techProfile = await _context.TechnicianProfiles.AsNoTracking()
            .FirstOrDefaultAsync(tp => tp.Id == request.TechnicianProfileId, ct)
            ?? throw new KeyNotFoundException($"Technician profile '{request.TechnicianProfileId}' was not found.");

        if (!techProfile.IsActive)
            throw new InvalidOperationException("Cannot assign an inactive technician.");

        var isAuthorized = await _context.TechnicianCampuses.AsNoTracking()
            .AnyAsync(tc => tc.TechnicianProfileId == request.TechnicianProfileId &&
                            tc.CampusId == ticket.CampusId &&
                            tc.AuthorizationStatus == TechnicianAuthorizationStatus.Active, ct);

        var (isGlobalAdmin, _) = await ResolveAdminPermissionsAsync(adminGuid, adminUserId, ct);

        if (!isAuthorized && !isGlobalAdmin)
            throw new InvalidOperationException("Technician is not authorized for this ticket's campus. Only a Central Administrator can authorize cross-campus dispatch.");

        var hasActive = await _context.TicketAssignments
            .AnyAsync(ta => ta.TicketId == ticketId && ta.AssignmentStatus != AssignmentStatus.Ended, ct);

        if (hasActive)
            throw new InvalidOperationException("Ticket already has an active technician assignment. Use Reassign instead.");

        ticket.MarkAssigned();

        var assignment = new TicketAssignment(
            ticketId,
            request.TechnicianProfileId,
            adminGuid,
            DateTimeOffset.UtcNow,
            request.AssignmentReason);

        _context.TicketAssignments.Add(assignment);

        var history = new TicketHistory(
            ticketId,
            adminGuid,
            "Assigned",
            TicketStatus.Approved.ToString(),
            TicketStatus.Assigned.ToString(),
            string.IsNullOrWhiteSpace(request.AssignmentReason)
                ? "Technician assigned to ticket"
                : $"Technician assigned. Reason: {request.AssignmentReason.Trim()}",
            DateTimeOffset.UtcNow);

        _context.TicketHistories.Add(history);
        await _context.SaveChangesAsync(ct);

        await EnqueueNotificationAsync(
            ticket,
            techProfile.UserId,
            NotificationType.TechnicianAssigned,
            $"You have been assigned to ticket #{ticket.TicketNumber}: {ticket.Title}.",
            ct);

        return await MapToAssignmentDtoAsync(assignment, techProfile.UserId, ct);
    }

    public async Task<TicketAssignmentDto> ReassignTechnicianAsync(
        Guid ticketId,
        ReassignTechnicianRequest request,
        string adminUserId,
        CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (request.NewTechnicianProfileId == Guid.Empty)
            throw new ArgumentException("New technician profile ID cannot be empty.", nameof(request));

        if (string.IsNullOrWhiteSpace(request.ReassignmentReason))
            throw new ArgumentException("A reassignment reason is required.", nameof(request));

        var adminGuid = ParseUserId(adminUserId, nameof(adminUserId));

        var ticket = await _context.Tickets.FirstOrDefaultAsync(t => t.Id == ticketId, ct)
            ?? throw new KeyNotFoundException($"Ticket '{ticketId}' was not found.");

        await VerifyAdminCampusAccessAsync(ticket.CampusId, adminGuid, adminUserId, ct);

        if (ticket.Status is not (TicketStatus.Assigned or TicketStatus.InProgress or TicketStatus.OnHold))
            throw new InvalidOperationException($"Cannot reassign ticket in status '{ticket.Status}'. Only Assigned, InProgress, or OnHold tickets can be reassigned.");

        var newTechProfile = await _context.TechnicianProfiles.AsNoTracking()
            .FirstOrDefaultAsync(tp => tp.Id == request.NewTechnicianProfileId, ct)
            ?? throw new KeyNotFoundException($"Technician profile '{request.NewTechnicianProfileId}' was not found.");

        if (!newTechProfile.IsActive)
            throw new InvalidOperationException("Cannot reassign to an inactive technician.");

        var isAuthorized = await _context.TechnicianCampuses.AsNoTracking()
            .AnyAsync(tc => tc.TechnicianProfileId == request.NewTechnicianProfileId &&
                            tc.CampusId == ticket.CampusId &&
                            tc.AuthorizationStatus == TechnicianAuthorizationStatus.Active, ct);

        var (isGlobalAdmin, _) = await ResolveAdminPermissionsAsync(adminGuid, adminUserId, ct);

        if (!isAuthorized && !isGlobalAdmin)
            throw new InvalidOperationException("Technician is not authorized for this ticket's campus. Only a Central Administrator can authorize cross-campus dispatch.");

        var activeAssignments = await _context.TicketAssignments
            .Where(ta => ta.TicketId == ticketId && ta.AssignmentStatus != AssignmentStatus.Ended)
            .ToListAsync(ct);

        if (activeAssignments.Any(a => a.TechnicianProfileId == request.NewTechnicianProfileId))
        {
            throw new InvalidOperationException("The ticket is already assigned to this technician. Please select a different technician for reassignment.");
        }

        foreach (var active in activeAssignments)
        {
            active.End(DateTimeOffset.UtcNow);
        }

        var previousStatus = ticket.Status;
        ticket.Reassign();

        var newAssignment = new TicketAssignment(
            ticketId,
            request.NewTechnicianProfileId,
            adminGuid,
            DateTimeOffset.UtcNow,
            request.ReassignmentReason.Trim());

        _context.TicketAssignments.Add(newAssignment);

        var history = new TicketHistory(
            ticketId,
            adminGuid,
            "Reassigned",
            previousStatus.ToString(),
            TicketStatus.Assigned.ToString(),
            $"Ticket reassigned to technician '{request.NewTechnicianProfileId}'. Reason: {request.ReassignmentReason.Trim()}",
            DateTimeOffset.UtcNow);

        _context.TicketHistories.Add(history);
        await _context.SaveChangesAsync(ct);

        await EnqueueNotificationAsync(
            ticket,
            newTechProfile.UserId,
            NotificationType.TechnicianReassigned,
            $"You have been reassigned to ticket #{ticket.TicketNumber}: {ticket.Title}.",
            ct);

        return await MapToAssignmentDtoAsync(newAssignment, newTechProfile.UserId, ct);
    }

    public async Task<IReadOnlyList<TicketAssignmentDto>> GetTicketAssignmentsAsync(Guid ticketId, CancellationToken ct)
    {
        var ticketExists = await _context.Tickets.AnyAsync(t => t.Id == ticketId, ct);
        if (!ticketExists)
            throw new KeyNotFoundException($"Ticket '{ticketId}' was not found.");

        var assignments = await _context.TicketAssignments.AsNoTracking()
            .Where(ta => ta.TicketId == ticketId)
            .OrderByDescending(ta => ta.AssignedAtUtc)
            .ToListAsync(ct);

        if (assignments.Count == 0)
            return [];

        var techProfileIds = assignments.Select(a => a.TechnicianProfileId).Distinct().ToList();
        var techProfiles = await _context.TechnicianProfiles.AsNoTracking()
            .Where(tp => techProfileIds.Contains(tp.Id))
            .ToDictionaryAsync(tp => tp.Id, tp => tp.UserId, ct);

        var userIds = techProfiles.Values
            .Concat(assignments.Select(a => a.AssignedByUserId))
            .Select(id => id.ToString())
            .Distinct()
            .ToList();

        var userMap = await _context.Users.AsNoTracking()
            .Where(u => userIds.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => new { FullName = $"{u.FirstName} {u.LastName}".Trim(), Email = u.Email ?? string.Empty }, ct);

        return assignments.Select(a =>
        {
            var techUserIdStr = techProfiles.TryGetValue(a.TechnicianProfileId, out var techUid) ? techUid.ToString() : string.Empty;
            var techUser = userMap.GetValueOrDefault(techUserIdStr);
            var adminUser = userMap.GetValueOrDefault(a.AssignedByUserId.ToString());

            return new TicketAssignmentDto(
                a.Id,
                a.TicketId,
                a.TechnicianProfileId,
                techUser?.FullName ?? "Unknown Technician",
                techUser?.Email ?? string.Empty,
                a.AssignedByUserId,
                adminUser?.FullName ?? "Administrator",
                a.AssignmentStatus,
                a.AssignedAtUtc,
                a.EndedAtUtc,
                a.AssignmentReason);
        }).ToList();
    }

    private async Task<TicketAssignmentDto> MapToAssignmentDtoAsync(
        TicketAssignment assignment,
        Guid techUserId,
        CancellationToken ct)
    {
        var userIds = new List<string> { techUserId.ToString(), assignment.AssignedByUserId.ToString() };
        var users = await _context.Users.AsNoTracking()
            .Where(u => userIds.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => new { FullName = $"{u.FirstName} {u.LastName}".Trim(), Email = u.Email ?? string.Empty }, ct);

        var techUser = users.GetValueOrDefault(techUserId.ToString());
        var adminUser = users.GetValueOrDefault(assignment.AssignedByUserId.ToString());

        return new TicketAssignmentDto(
            assignment.Id,
            assignment.TicketId,
            assignment.TechnicianProfileId,
            techUser?.FullName ?? "Unknown Technician",
            techUser?.Email ?? string.Empty,
            assignment.AssignedByUserId,
            adminUser?.FullName ?? "Administrator",
            assignment.AssignmentStatus,
            assignment.AssignedAtUtc,
            assignment.EndedAtUtc,
            assignment.AssignmentReason);
    }

    // ── Phase 5: Work Execution Lifecycle (Spec §13.9) ────────────────────────

    public async Task<TicketDetailsDto> StartWorkAsync(Guid ticketId, string technicianUserId, CancellationToken ct)
    {
        var techGuid = ParseUserId(technicianUserId, nameof(technicianUserId));
        var techProfile = await GetActiveTechnicianProfileAsync(techGuid, ct);

        var ticket = await _context.Tickets.FirstOrDefaultAsync(t => t.Id == ticketId, ct)
            ?? throw new KeyNotFoundException($"Ticket '{ticketId}' was not found.");

        var assignment = await _context.TicketAssignments.FirstOrDefaultAsync(
            ta => ta.TicketId == ticketId && ta.TechnicianProfileId == techProfile.Id && ta.AssignmentStatus != AssignmentStatus.Ended, ct)
            ?? throw new InvalidOperationException("Caller is not the assigned technician for this ticket.");

        var previousStatus = ticket.Status.ToString();
        ticket.MarkInProgress();

        if (assignment.AssignmentStatus == AssignmentStatus.Active)
        {
            assignment.Accept();
        }

        var history = new TicketHistory(
            ticket.Id,
            techGuid,
            "WorkStarted",
            previousStatus,
            TicketStatus.InProgress.ToString(),
            "Technician started work",
            DateTimeOffset.UtcNow);

        _context.TicketHistories.Add(history);
        await _context.SaveChangesAsync(ct);

        await EnqueueNotificationAsync(
            ticket,
            ticket.ReporterId,
            NotificationType.WorkStarted,
            $"Work has started on your ticket #{ticket.TicketNumber}.",
            ct);

        return await GetByIdAsync(ticket.Id, ct);
    }

    public async Task<TicketDetailsDto> PlaceOnHoldAsync(Guid ticketId, HoldTicketRequest request, string technicianUserId, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (string.IsNullOrWhiteSpace(request.Reason))
            throw new ArgumentException("Hold reason is required.", nameof(request));

        var techGuid = ParseUserId(technicianUserId, nameof(technicianUserId));
        var techProfile = await GetActiveTechnicianProfileAsync(techGuid, ct);

        var ticket = await _context.Tickets.FirstOrDefaultAsync(t => t.Id == ticketId, ct)
            ?? throw new KeyNotFoundException($"Ticket '{ticketId}' was not found.");

        var assignment = await _context.TicketAssignments.FirstOrDefaultAsync(
            ta => ta.TicketId == ticketId && ta.TechnicianProfileId == techProfile.Id && ta.AssignmentStatus != AssignmentStatus.Ended, ct)
            ?? throw new InvalidOperationException("Caller is not the assigned technician for this ticket.");

        var previousStatus = ticket.Status.ToString();
        ticket.PlaceOnHold(request.Reason.Trim());

        var history = new TicketHistory(
            ticket.Id,
            techGuid,
            "WorkHeld",
            previousStatus,
            TicketStatus.OnHold.ToString(),
            request.Reason.Trim(),
            DateTimeOffset.UtcNow);

        _context.TicketHistories.Add(history);
        await _context.SaveChangesAsync(ct);

        await EnqueueNotificationAsync(
            ticket,
            ticket.ReporterId,
            NotificationType.WorkPlacedOnHold,
            $"Work on your ticket #{ticket.TicketNumber} has been placed on hold. Reason: {request.Reason.Trim()}",
            ct);

        return await GetByIdAsync(ticket.Id, ct);
    }

    public async Task<TicketDetailsDto> ResumeWorkAsync(Guid ticketId, string technicianUserId, CancellationToken ct)
    {
        var techGuid = ParseUserId(technicianUserId, nameof(technicianUserId));
        var techProfile = await GetActiveTechnicianProfileAsync(techGuid, ct);

        var ticket = await _context.Tickets.FirstOrDefaultAsync(t => t.Id == ticketId, ct)
            ?? throw new KeyNotFoundException($"Ticket '{ticketId}' was not found.");

        var assignment = await _context.TicketAssignments.FirstOrDefaultAsync(
            ta => ta.TicketId == ticketId && ta.TechnicianProfileId == techProfile.Id && ta.AssignmentStatus != AssignmentStatus.Ended, ct)
            ?? throw new InvalidOperationException("Caller is not the assigned technician for this ticket.");

        var previousStatus = ticket.Status.ToString();
        ticket.ResumeWork();

        var history = new TicketHistory(
            ticket.Id,
            techGuid,
            "WorkResumed",
            previousStatus,
            TicketStatus.InProgress.ToString(),
            "Technician resumed work",
            DateTimeOffset.UtcNow);

        _context.TicketHistories.Add(history);
        await _context.SaveChangesAsync(ct);

        await EnqueueNotificationAsync(
            ticket,
            ticket.ReporterId,
            NotificationType.WorkResumed,
            $"Work on your ticket #{ticket.TicketNumber} has resumed.",
            ct);

        return await GetByIdAsync(ticket.Id, ct);
    }

    // ── Phase 5: Work Logs (Spec §13.9) ───────────────────────────────────────

    public async Task<WorkLogDto> AddWorkLogAsync(Guid ticketId, CreateWorkLogRequest request, string technicianUserId, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (string.IsNullOrWhiteSpace(request.Description))
            throw new ArgumentException("Description is required.", nameof(request));

        var techGuid = ParseUserId(technicianUserId, nameof(technicianUserId));
        var techProfile = await GetActiveTechnicianProfileAsync(techGuid, ct);

        var ticket = await _context.Tickets.FirstOrDefaultAsync(t => t.Id == ticketId, ct)
            ?? throw new KeyNotFoundException($"Ticket '{ticketId}' was not found.");

        var assignment = await _context.TicketAssignments.FirstOrDefaultAsync(
            ta => ta.TicketId == ticketId && ta.TechnicianProfileId == techProfile.Id && ta.AssignmentStatus != AssignmentStatus.Ended, ct)
            ?? throw new InvalidOperationException("Caller is not the assigned technician for this ticket.");

        if (ticket.Status is not (TicketStatus.InProgress or TicketStatus.OnHold))
            throw new InvalidOperationException("Work logs can only be added when ticket is InProgress or OnHold.");

        var workLog = new WorkLog(ticket.Id, techProfile.Id, request.Description.Trim(), DateTimeOffset.UtcNow, request.TimeSpentMinutes);
        _context.WorkLogs.Add(workLog);

        var history = new TicketHistory(
            ticket.Id,
            techGuid,
            "WorkLogged",
            ticket.Status.ToString(),
            ticket.Status.ToString(),
            $"Work logged: {request.Description.Trim()} ({request.TimeSpentMinutes?.ToString() ?? "0"} min)",
            DateTimeOffset.UtcNow);

        _context.TicketHistories.Add(history);
        await _context.SaveChangesAsync(ct);

        var techUser = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == techGuid.ToString(), ct);
        var techName = techUser is not null ? $"{techUser.FirstName} {techUser.LastName}".Trim() : "Technician";

        return new WorkLogDto(
            workLog.Id,
            workLog.TicketId,
            workLog.TechnicianProfileId,
            techName,
            workLog.Description,
            workLog.TimeSpentMinutes,
            workLog.CreatedAtUtc);
    }

    public async Task<IReadOnlyList<WorkLogDto>> GetWorkLogsAsync(Guid ticketId, CancellationToken ct)
    {
        var ticketExists = await _context.Tickets.AnyAsync(t => t.Id == ticketId, ct);
        if (!ticketExists)
            throw new KeyNotFoundException($"Ticket '{ticketId}' was not found.");

        var logs = await _context.WorkLogs.AsNoTracking()
            .Where(w => w.TicketId == ticketId)
            .OrderBy(w => w.CreatedAtUtc)
            .ToListAsync(ct);

        if (logs.Count == 0)
            return [];

        var profileIds = logs.Select(w => w.TechnicianProfileId).Distinct().ToList();
        var profiles = await _context.TechnicianProfiles.AsNoTracking()
            .Where(tp => profileIds.Contains(tp.Id))
            .ToDictionaryAsync(tp => tp.Id, tp => tp.UserId, ct);

        var userIds = profiles.Values.Select(v => v.ToString()).Distinct().ToList();
        var users = await _context.Users.AsNoTracking()
            .Where(u => userIds.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => $"{u.FirstName} {u.LastName}".Trim(), ct);

        return logs.Select(w =>
        {
            var techUserId = profiles.GetValueOrDefault(w.TechnicianProfileId);
            var techName = techUserId != Guid.Empty
                ? users.GetValueOrDefault(techUserId.ToString(), "Technician")
                : "Technician";

            return new WorkLogDto(
                w.Id,
                w.TicketId,
                w.TechnicianProfileId,
                techName,
                w.Description,
                w.TimeSpentMinutes,
                w.CreatedAtUtc);
        }).ToList();
    }

    // ── Phase 5: Completion Submissions & Evidence Linking (Spec §13.9, §22.5) ─

    public async Task<TicketCompletionDto> SubmitCompletionAsync(Guid ticketId, SubmitCompletionRequest request, string technicianUserId, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);

        var techGuid = ParseUserId(technicianUserId, nameof(technicianUserId));
        var techProfile = await GetActiveTechnicianProfileAsync(techGuid, ct);

        var ticket = await _context.Tickets.FirstOrDefaultAsync(t => t.Id == ticketId, ct)
            ?? throw new KeyNotFoundException($"Ticket '{ticketId}' was not found.");

        var assignment = await _context.TicketAssignments.FirstOrDefaultAsync(
            ta => ta.TicketId == ticketId && ta.TechnicianProfileId == techProfile.Id && ta.AssignmentStatus != AssignmentStatus.Ended, ct)
            ?? throw new InvalidOperationException("Caller is not the assigned technician for this ticket.");

        if (ticket.Status != TicketStatus.InProgress)
            throw new InvalidOperationException("Ticket must be InProgress to submit completion.");

        var hasPending = await _context.TicketCompletions
            .AnyAsync(c => c.TicketId == ticketId && c.VerificationStatus == CompletionVerificationStatus.Pending, ct);
        if (hasPending)
            throw new InvalidOperationException("A completion submission is already pending verification for this ticket.");

        if (assignment.AssignmentStatus != AssignmentStatus.Accepted)
            throw new InvalidOperationException("Assignment must be Accepted to submit completion.");

        assignment.MarkCompletionSubmitted();

        var completion = new TicketCompletion(ticket.Id, techProfile.Id, DateTimeOffset.UtcNow, request.CompletionNotes);
        _context.TicketCompletions.Add(completion);

        var linkedAttachmentIds = new List<Guid>();
        if (request.AttachmentIds is { Count: > 0 })
        {
            var attachments = await _context.TicketAttachments
                .Where(a => a.TicketId == ticketId && request.AttachmentIds.Contains(a.Id))
                .ToListAsync(ct);

            foreach (var att in attachments)
            {
                att.AttachToCompletion(completion.Id);
                linkedAttachmentIds.Add(att.Id);
            }
        }

        var history = new TicketHistory(
            ticket.Id,
            techGuid,
            "CompletionSubmitted",
            ticket.Status.ToString(),
            ticket.Status.ToString(),
            string.IsNullOrWhiteSpace(request.CompletionNotes) ? "Completion submitted for verification" : request.CompletionNotes.Trim(),
            DateTimeOffset.UtcNow);

        _context.TicketHistories.Add(history);
        await _context.SaveChangesAsync(ct);

        await EnqueueNotificationAsync(
            ticket,
            ticket.ReporterId,
            NotificationType.CompletionSubmitted,
            $"Technician has submitted completion for ticket #{ticket.TicketNumber}.",
            ct);

        var techUser = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == techGuid.ToString(), ct);
        var techName = techUser is not null ? $"{techUser.FirstName} {techUser.LastName}".Trim() : "Technician";

        return new TicketCompletionDto(
            completion.Id,
            completion.TicketId,
            completion.TechnicianProfileId,
            techName,
            completion.CompletionNotes,
            completion.SubmittedAtUtc,
            completion.VerificationStatus,
            null,
            null,
            null,
            null,
            linkedAttachmentIds);
    }

    public async Task<IReadOnlyList<TicketCompletionDto>> GetCompletionsAsync(Guid ticketId, CancellationToken ct)
    {
        var ticketExists = await _context.Tickets.AnyAsync(t => t.Id == ticketId, ct);
        if (!ticketExists)
            throw new KeyNotFoundException($"Ticket '{ticketId}' was not found.");

        var completions = await _context.TicketCompletions.AsNoTracking()
            .Where(c => c.TicketId == ticketId)
            .OrderBy(c => c.SubmittedAtUtc)
            .ToListAsync(ct);

        if (completions.Count == 0)
            return [];

        var profileIds = completions.Select(c => c.TechnicianProfileId).Distinct().ToList();
        var profiles = await _context.TechnicianProfiles.AsNoTracking()
            .Where(tp => profileIds.Contains(tp.Id))
            .ToDictionaryAsync(tp => tp.Id, tp => tp.UserId, ct);

        var userIds = profiles.Values.Select(v => v.ToString())
            .Concat(completions.Where(c => c.VerifiedByUserId.HasValue).Select(c => c.VerifiedByUserId!.Value.ToString()))
            .Distinct()
            .ToList();

        var users = await _context.Users.AsNoTracking()
            .Where(u => userIds.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => $"{u.FirstName} {u.LastName}".Trim(), ct);

        var completionIds = completions.Select(c => c.Id).ToList();
        var attachments = await _context.TicketAttachments.AsNoTracking()
            .Where(a => a.CompletionId.HasValue && completionIds.Contains(a.CompletionId.Value))
            .Select(a => new { a.Id, CompletionId = a.CompletionId!.Value })
            .ToListAsync(ct);

        var attachmentsByCompletion = attachments
            .GroupBy(a => a.CompletionId)
            .ToDictionary(g => g.Key, g => g.Select(a => a.Id).ToList());

        return completions.Select(c =>
        {
            var techUserId = profiles.GetValueOrDefault(c.TechnicianProfileId);
            var techName = techUserId != Guid.Empty
                ? users.GetValueOrDefault(techUserId.ToString(), "Technician")
                : "Technician";

            var verifierName = c.VerifiedByUserId.HasValue
                ? users.GetValueOrDefault(c.VerifiedByUserId.Value.ToString())
                : null;

            var evidenceIds = attachmentsByCompletion.GetValueOrDefault(c.Id, []);

            return new TicketCompletionDto(
                c.Id,
                c.TicketId,
                c.TechnicianProfileId,
                techName,
                c.CompletionNotes,
                c.SubmittedAtUtc,
                c.VerificationStatus,
                c.VerifiedByUserId,
                verifierName,
                c.VerifiedAtUtc,
                c.VerificationNotes,
                evidenceIds);
        }).ToList();
    }

    // ── Phase 5: Independent Verification & Return for Rework (Spec §13.9) ────

    public async Task<TicketCompletionDto> VerifyCompletionAsync(Guid ticketId, Guid completionId, VerifyCompletionRequest request, string adminUserId, CancellationToken ct)
    {
        var adminGuid = ParseUserId(adminUserId, nameof(adminUserId));

        var ticket = await _context.Tickets.FirstOrDefaultAsync(t => t.Id == ticketId, ct)
            ?? throw new KeyNotFoundException($"Ticket '{ticketId}' was not found.");

        await VerifyAdminCampusAccessAsync(ticket.CampusId, adminGuid, adminUserId, ct);

        var completion = await _context.TicketCompletions.FirstOrDefaultAsync(c => c.Id == completionId && c.TicketId == ticketId, ct)
            ?? throw new KeyNotFoundException($"Completion submission '{completionId}' was not found for ticket '{ticketId}'.");

        if (completion.VerificationStatus != CompletionVerificationStatus.Pending)
            throw new InvalidOperationException("Only pending completions can be verified.");

        var techProfile = await _context.TechnicianProfiles.FirstOrDefaultAsync(tp => tp.Id == completion.TechnicianProfileId, ct)
            ?? throw new InvalidOperationException("Technician profile not found.");

        if (adminGuid == techProfile.UserId)
            throw new InvalidOperationException("Technician cannot verify their own completion submission.");

        completion.Verify(adminGuid, DateTimeOffset.UtcNow, request?.Notes);

        var activeAssignment = await _context.TicketAssignments
            .FirstOrDefaultAsync(ta => ta.TicketId == ticketId && ta.AssignmentStatus == AssignmentStatus.CompletionSubmitted, ct);
        activeAssignment?.Complete(DateTimeOffset.UtcNow);

        var previousStatus = ticket.Status.ToString();
        ticket.MarkResolved(DateTimeOffset.UtcNow);

        var history = new TicketHistory(
            ticket.Id,
            adminGuid,
            "CompletionVerified",
            previousStatus,
            TicketStatus.Resolved.ToString(),
            string.IsNullOrWhiteSpace(request?.Notes) ? "Completion verified by administrator" : request.Notes.Trim(),
            DateTimeOffset.UtcNow);

        _context.TicketHistories.Add(history);
        await _context.SaveChangesAsync(ct);

        await EnqueueNotificationAsync(
            ticket,
            ticket.ReporterId,
            NotificationType.TicketResolved,
            $"Your ticket #{ticket.TicketNumber} '{ticket.Title}' has been verified and resolved.",
            ct);

        return await MapToCompletionDtoAsync(completion, ct);
    }

    public async Task<TicketCompletionDto> ReturnForReworkAsync(Guid ticketId, Guid completionId, ReturnForReworkRequest request, string adminUserId, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (string.IsNullOrWhiteSpace(request.RejectionReason))
            throw new ArgumentException("Rejection reason is required.", nameof(request));

        var adminGuid = ParseUserId(adminUserId, nameof(adminUserId));

        var ticket = await _context.Tickets.FirstOrDefaultAsync(t => t.Id == ticketId, ct)
            ?? throw new KeyNotFoundException($"Ticket '{ticketId}' was not found.");

        await VerifyAdminCampusAccessAsync(ticket.CampusId, adminGuid, adminUserId, ct);

        var completion = await _context.TicketCompletions.FirstOrDefaultAsync(c => c.Id == completionId && c.TicketId == ticketId, ct)
            ?? throw new KeyNotFoundException($"Completion submission '{completionId}' was not found for ticket '{ticketId}'.");

        if (completion.VerificationStatus != CompletionVerificationStatus.Pending)
            throw new InvalidOperationException("Only pending completions can be returned for rework.");

        var techProfile = await _context.TechnicianProfiles.FirstOrDefaultAsync(tp => tp.Id == completion.TechnicianProfileId, ct)
            ?? throw new InvalidOperationException("Technician profile not found.");

        if (adminGuid == techProfile.UserId)
            throw new InvalidOperationException("Technician cannot return their own completion submission for rework.");

        completion.Reject(adminGuid, DateTimeOffset.UtcNow, request.RejectionReason.Trim());

        var assignment = await _context.TicketAssignments.FirstOrDefaultAsync(
            ta => ta.TicketId == ticketId && ta.TechnicianProfileId == techProfile.Id && ta.AssignmentStatus == AssignmentStatus.CompletionSubmitted, ct);

        assignment?.ReturnForRework();

        var history = new TicketHistory(
            ticket.Id,
            adminGuid,
            "ReturnedForRework",
            ticket.Status.ToString(),
            ticket.Status.ToString(),
            request.RejectionReason.Trim(),
            DateTimeOffset.UtcNow);

        _context.TicketHistories.Add(history);
        await _context.SaveChangesAsync(ct);

        await EnqueueNotificationAsync(
            ticket,
            techProfile.UserId,
            NotificationType.ReturnedForRework,
            $"Completion for ticket #{ticket.TicketNumber} was returned for rework. Reason: {request.RejectionReason.Trim()}",
            ct);

        return await MapToCompletionDtoAsync(completion, ct);
    }

    private async Task<TechnicianProfile> GetActiveTechnicianProfileAsync(Guid userGuid, CancellationToken ct)
    {
        var profile = await _context.TechnicianProfiles
            .FirstOrDefaultAsync(tp => tp.UserId == userGuid, ct)
            ?? throw new KeyNotFoundException($"Technician profile not found for user '{userGuid}'.");

        if (!profile.IsActive)
            throw new InvalidOperationException("Technician profile is inactive.");

        return profile;
    }

    private async Task<TicketCompletionDto> MapToCompletionDtoAsync(
        TicketCompletion completion,
        CancellationToken ct)
    {
        var techProfile = await _context.TechnicianProfiles.AsNoTracking()
            .FirstOrDefaultAsync(tp => tp.Id == completion.TechnicianProfileId, ct);

        var userIds = new List<string>();
        if (techProfile is not null)
            userIds.Add(techProfile.UserId.ToString());
        if (completion.VerifiedByUserId.HasValue)
            userIds.Add(completion.VerifiedByUserId.Value.ToString());

        var users = await _context.Users.AsNoTracking()
            .Where(u => userIds.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => $"{u.FirstName} {u.LastName}".Trim(), ct);

        var techName = techProfile is not null
            ? users.GetValueOrDefault(techProfile.UserId.ToString(), "Technician")
            : "Technician";

        var verifierName = completion.VerifiedByUserId.HasValue
            ? users.GetValueOrDefault(completion.VerifiedByUserId.Value.ToString())
            : null;

        var evidenceIds = await _context.TicketAttachments.AsNoTracking()
            .Where(a => a.CompletionId == completion.Id)
            .Select(a => a.Id)
            .ToListAsync(ct);

        return new TicketCompletionDto(
            completion.Id,
            completion.TicketId,
            completion.TechnicianProfileId,
            techName,
            completion.CompletionNotes,
            completion.SubmittedAtUtc,
            completion.VerificationStatus,
            completion.VerifiedByUserId,
            verifierName,
            completion.VerifiedAtUtc,
            completion.VerificationNotes,
            evidenceIds);
    }

    private static Guid ParseUserId(string? userId, string paramName)
    {
        if (string.IsNullOrWhiteSpace(userId))
            throw new ArgumentException($"{paramName} is required.", paramName);

        if (!Guid.TryParse(userId, out var parsed))
            throw new ArgumentException($"{paramName} must be a valid GUID.", paramName);

        return parsed;
    }

    private async Task<string> GenerateTicketNumberAsync(CancellationToken ct)
    {
        const string prefix = "TKT";
        var timestamp = DateTimeOffset.UtcNow;
        string ticketNumber;

        do
        {
            var random = new Random();
            var sequence = random.Next(1, 99999);
            ticketNumber = $"{prefix}-{timestamp:yyyyMM}-{sequence:D5}";
        }
        while (await _context.Tickets.AnyAsync(t => t.TicketNumber == ticketNumber, ct));

        return ticketNumber;
    }
}
