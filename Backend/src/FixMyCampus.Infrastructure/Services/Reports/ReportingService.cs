using FixMyCampus.Application.DTOs.Reports;
using FixMyCampus.Application.DTOs.Tickets;
using FixMyCampus.Application.Interfaces.Reports;
using FixMyCampus.Domain.Entities;
using FixMyCampus.Domain.Enums;
using FixMyCampus.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FixMyCampus.Infrastructure.Services.Reports;

public class ReportingService(ApplicationDbContext context) : IReportingService
{
    public async Task<TicketReportDto> GetTicketReportAsync(
        TicketReportQuery query,
        string requestingUserId,
        CancellationToken ct = default)
    {
        var q = context.Tickets
            .AsNoTracking()
            .AsQueryable();

        if (query.FromDate.HasValue)
            q = q.Where(t => t.CreatedAt >= query.FromDate.Value);

        if (query.ToDate.HasValue)
            q = q.Where(t => t.CreatedAt <= query.ToDate.Value);

        if (query.CampusId.HasValue)
            q = q.Where(t => t.CampusId == query.CampusId.Value);

        if (query.BuildingId.HasValue)
            q = q.Where(t => t.BuildingId == query.BuildingId.Value);

        if (query.CategoryId.HasValue)
            q = q.Where(t => t.CategoryId == query.CategoryId.Value);

        if (query.Priority.HasValue)
            q = q.Where(t => t.Priority == query.Priority.Value);

        if (query.Status.HasValue)
            q = q.Where(t => t.Status == query.Status.Value);

        var list = await q.ToListAsync(ct);
        var categories = await context.Categories.AsNoTracking().ToDictionaryAsync(c => c.Id, c => c.Name, ct);

        int total = list.Count;

        var byStatus = list.GroupBy(t => t.Status.ToString()).ToDictionary(g => g.Key, g => g.Count());
        var byPriority = list.GroupBy(t => t.Priority.ToString()).ToDictionary(g => g.Key, g => g.Count());
        var byCategory = list.GroupBy(t => categories.TryGetValue(t.CategoryId, out var name) ? name : "Unknown")
            .ToDictionary(g => g.Key, g => g.Count());

        var items = list.Select(t => new TicketListDto(
            t.Id,
            t.TicketNumber,
            t.Title,
            t.Priority,
            t.Status,
            t.CampusId,
            t.CreatedAt)).ToList();

        return new TicketReportDto(total, byStatus, byPriority, byCategory, items);
    }

    public async Task<SlaComplianceReportDto> GetSlaReportAsync(
        SlaReportQuery query,
        string requestingUserId,
        CancellationToken ct = default)
    {
        var q = context.Tickets
            .AsNoTracking()
            .AsQueryable();

        if (query.FromDate.HasValue)
            q = q.Where(t => t.CreatedAt >= query.FromDate.Value);

        if (query.ToDate.HasValue)
            q = q.Where(t => t.CreatedAt <= query.ToDate.Value);

        if (query.CampusId.HasValue)
            q = q.Where(t => t.CampusId == query.CampusId.Value);

        var tickets = await q.ToListAsync(ct);
        var policies = await context.SlaPolicies.AsNoTracking().Where(p => p.IsActive).ToListAsync(ct);

        int totalEvaluated = tickets.Count;
        if (totalEvaluated == 0)
        {
            return new SlaComplianceReportDto(0, 0, 0, 100.0, null);
        }

        int breached = 0;
        int met = 0;
        var resolutionHoursList = new List<double>();

        foreach (var t in tickets)
        {
            var matchedPolicy = policies
                .Where(p => p.Priority == t.Priority &&
                           (p.CampusId == null || p.CampusId == t.CampusId) &&
                           (p.CategoryId == null || p.CategoryId == t.CategoryId))
                .OrderByDescending(p => p.CampusId == t.CampusId && p.CategoryId == t.CategoryId)
                .ThenByDescending(p => p.CampusId == t.CampusId)
                .ThenByDescending(p => p.CategoryId == t.CategoryId)
                .FirstOrDefault();

            int slaHours = matchedPolicy?.ResolutionTargetHours ?? GetDefaultResolutionHours(t.Priority);
            var deadline = t.CreatedAt.AddHours(slaHours);

            if (t.ResolvedAtUtc.HasValue)
            {
                resolutionHoursList.Add((t.ResolvedAtUtc.Value - t.CreatedAt).TotalHours);
                if (t.ResolvedAtUtc.Value <= deadline)
                    met++;
                else
                    breached++;
            }
            else
            {
                if (DateTimeOffset.UtcNow > deadline)
                    breached++;
                else
                    met++;
            }
        }

        double compliance = totalEvaluated > 0 ? (met * 100.0) / totalEvaluated : 100.0;
        double? avgHours = resolutionHoursList.Count > 0 ? resolutionHoursList.Average() : null;

        return new SlaComplianceReportDto(totalEvaluated, met, breached, compliance, avgHours);
    }

    public async Task<IReadOnlyList<TechnicianPerformanceReportDto>> GetTechnicianPerformanceReportAsync(
        DateTimeOffset? fromDate,
        DateTimeOffset? toDate,
        Guid? campusId,
        string requestingUserId,
        CancellationToken ct = default)
    {
        var techProfiles = await context.TechnicianProfiles.AsNoTracking().ToListAsync(ct);
        var users = await context.Users.AsNoTracking().ToListAsync(ct);
        var userDict = users.ToDictionary(u => u.Id, u => $"{u.FirstName} {u.LastName}");

        var ticketsQuery = context.Tickets.AsNoTracking().AsQueryable();
        if (campusId.HasValue)
            ticketsQuery = ticketsQuery.Where(t => t.CampusId == campusId.Value);

        var tickets = await ticketsQuery.ToListAsync(ct);
        var ticketDict = tickets.ToDictionary(t => t.Id);

        var assignmentsQuery = context.TicketAssignments.AsNoTracking().AsQueryable();
        if (fromDate.HasValue)
            assignmentsQuery = assignmentsQuery.Where(a => a.AssignedAtUtc >= fromDate.Value);
        if (toDate.HasValue)
            assignmentsQuery = assignmentsQuery.Where(a => a.AssignedAtUtc <= toDate.Value);

        var assignments = await assignmentsQuery.ToListAsync(ct);

        var result = new List<TechnicianPerformanceReportDto>();

        foreach (var tp in techProfiles)
        {
            var techAssignments = assignments
                .Where(a => a.TechnicianProfileId == tp.Id && ticketDict.ContainsKey(a.TicketId))
                .ToList();

            int completed = techAssignments.Count(a => ticketDict[a.TicketId].Status == TicketStatus.Resolved);
            int inProgress = techAssignments.Count(a => ticketDict[a.TicketId].Status == TicketStatus.InProgress ||
                                                       ticketDict[a.TicketId].Status == TicketStatus.OnHold);

            var resolvedDurations = techAssignments
                .Where(a => ticketDict[a.TicketId].ResolvedAtUtc.HasValue)
                .Select(a => (ticketDict[a.TicketId].ResolvedAtUtc!.Value - a.AssignedAtUtc).TotalHours)
                .ToList();

            double? avgHours = resolvedDurations.Count > 0 ? resolvedDurations.Average() : null;
            string fullName = userDict.TryGetValue(tp.UserId.ToString(), out var name) ? name : "Unknown Technician";

            result.Add(new TechnicianPerformanceReportDto(
                tp.Id,
                fullName,
                tp.EmployeeIdentifier ?? string.Empty,
                completed,
                inProgress,
                avgHours));
        }

        return result;
    }

    public async Task<IReadOnlyList<CampusComparisonReportDto>> GetCampusComparisonReportAsync(
        DateTimeOffset? fromDate,
        DateTimeOffset? toDate,
        string requestingUserId,
        CancellationToken ct = default)
    {
        var campuses = await context.Campuses.AsNoTracking().ToListAsync(ct);
        var policies = await context.SlaPolicies.AsNoTracking().Where(p => p.IsActive).ToListAsync(ct);

        var ticketsQuery = context.Tickets
            .AsNoTracking()
            .AsQueryable();

        if (fromDate.HasValue)
            ticketsQuery = ticketsQuery.Where(t => t.CreatedAt >= fromDate.Value);

        if (toDate.HasValue)
            ticketsQuery = ticketsQuery.Where(t => t.CreatedAt <= toDate.Value);

        var tickets = await ticketsQuery.ToListAsync(ct);

        var result = new List<CampusComparisonReportDto>();

        foreach (var campus in campuses)
        {
            var campusTickets = tickets.Where(t => t.CampusId == campus.Id).ToList();
            int total = campusTickets.Count;
            int resolved = campusTickets.Count(t => t.Status == TicketStatus.Resolved);
            int breached = 0;

            foreach (var t in campusTickets)
            {
                var matchedPolicy = policies
                    .Where(p => p.Priority == t.Priority &&
                               (p.CampusId == null || p.CampusId == t.CampusId) &&
                               (p.CategoryId == null || p.CategoryId == t.CategoryId))
                    .OrderByDescending(p => p.CampusId == t.CampusId && p.CategoryId == t.CategoryId)
                    .ThenByDescending(p => p.CampusId == t.CampusId)
                    .ThenByDescending(p => p.CategoryId == t.CategoryId)
                    .FirstOrDefault();

                int slaHours = matchedPolicy?.ResolutionTargetHours ?? GetDefaultResolutionHours(t.Priority);
                var deadline = t.CreatedAt.AddHours(slaHours);
                if ((t.ResolvedAtUtc.HasValue && t.ResolvedAtUtc.Value > deadline) ||
                    (!t.ResolvedAtUtc.HasValue && DateTimeOffset.UtcNow > deadline))
                {
                    breached++;
                }
            }

            int met = total - breached;
            double compliance = total > 0 ? (met * 100.0) / total : 100.0;

            result.Add(new CampusComparisonReportDto(
                campus.Id,
                campus.Name,
                total,
                resolved,
                breached,
                compliance));
        }

        return result;
    }

    private static int GetDefaultResolutionHours(TicketPriority priority) => priority switch
    {
        TicketPriority.Critical => 12,
        TicketPriority.High => 24,
        TicketPriority.Medium => 48,
        TicketPriority.Low => 96,
        _ => 48
    };
}
