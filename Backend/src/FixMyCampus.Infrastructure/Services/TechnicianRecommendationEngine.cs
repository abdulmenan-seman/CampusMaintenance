using FixMyCampus.Application.DTOs.Technicians;
using FixMyCampus.Application.Interfaces.Technicians;
using FixMyCampus.Domain.Entities;
using FixMyCampus.Domain.Enums;
using FixMyCampus.Infrastructure.Identity;
using FixMyCampus.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FixMyCampus.Infrastructure.Services;

public class TechnicianRecommendationEngine(ApplicationDbContext context) : ITechnicianRecommendationEngine
{
    private readonly ApplicationDbContext _context = context;

    public Task<IReadOnlyList<RecommendedTechnicianDto>> GetRecommendationsForTicketAsync(
        Guid ticketId,
        CancellationToken ct = default) =>
        GetRecommendationsForTicketAsync(ticketId, false, ct);

    public async Task<IReadOnlyList<RecommendedTechnicianDto>> GetRecommendationsForTicketAsync(
        Guid ticketId,
        bool includeCrossCampus,
        CancellationToken ct = default)
    {
        var ticket = await _context.Tickets.AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == ticketId, ct);

        if (ticket is null)
            throw new KeyNotFoundException($"Ticket '{ticketId}' was not found.");

        // 1. Retrieve required skills for ticket's category
        var requiredSkillIds = await _context.CategorySkills.AsNoTracking()
            .Where(cs => cs.CategoryId == ticket.CategoryId)
            .Select(cs => cs.SkillId)
            .ToListAsync(ct);

        // 2. Query active campus authorizations for the ticket's campus
        var authorizedProfileIds = await _context.TechnicianCampuses.AsNoTracking()
            .Where(tc => tc.CampusId == ticket.CampusId &&
                         tc.AuthorizationStatus == TechnicianAuthorizationStatus.Active)
            .Select(tc => tc.TechnicianProfileId)
            .Distinct()
            .ToListAsync(ct);

        var authorizedSet = authorizedProfileIds.ToHashSet();

        // 3. Query candidate technician profiles:
        // Local triage (includeCrossCampus = false) requires campus authorization (Spec §4.13 rule 4).
        // Central admin override (includeCrossCampus = true) evaluates all active technicians.
        var profileQuery = _context.TechnicianProfiles.AsNoTracking()
            .Include(tp => tp.Skills)
            .Where(tp => tp.IsActive);

        if (!includeCrossCampus)
        {
            profileQuery = profileQuery.Where(tp => authorizedProfileIds.Contains(tp.Id));
        }

        var candidateProfiles = await profileQuery.ToListAsync(ct);

        if (candidateProfiles.Count == 0)
            return [];

        // 4. Resolve Identity users in a single query (using FirstName + LastName)
        var userIds = candidateProfiles.Select(p => p.UserId.ToString()).Distinct().ToList();
        var userMap = await _context.Users.AsNoTracking()
            .Where(u => userIds.Contains(u.Id) && u.AccountStatus == AccountStatus.Active)
            .ToDictionaryAsync(
                u => u.Id,
                u => new { FullName = $"{u.FirstName} {u.LastName}".Trim(), Email = u.Email ?? string.Empty },
                ct);

        // Filter out any candidates whose Identity accounts are suspended or missing
        candidateProfiles = candidateProfiles
            .Where(p => userMap.ContainsKey(p.UserId.ToString()))
            .ToList();

        if (candidateProfiles.Count == 0)
            return [];

        // 5. Query active workload count per technician using explicit LINQ join
        var candidateIds = candidateProfiles.Select(p => p.Id).ToList();
        var workloadMap = await (from ta in _context.TicketAssignments.AsNoTracking()
                                 join t in _context.Tickets.AsNoTracking() on ta.TicketId equals t.Id
                                 where candidateIds.Contains(ta.TechnicianProfileId) &&
                                       ta.AssignmentStatus != AssignmentStatus.Ended &&
                                       (t.Status == TicketStatus.Assigned ||
                                        t.Status == TicketStatus.InProgress ||
                                        t.Status == TicketStatus.OnHold)
                                 group ta by ta.TechnicianProfileId into g
                                 select new { TechnicianProfileId = g.Key, Count = g.Count() })
                                .ToDictionaryAsync(x => x.TechnicianProfileId, x => x.Count, ct);

        // 5b. Active assignment check: identify technician currently assigned to this ticket (if any)
        var currentlyAssignedTechIds = (await _context.TicketAssignments.AsNoTracking()
            .Where(ta => ta.TicketId == ticketId && ta.AssignmentStatus != AssignmentStatus.Ended)
            .Select(ta => ta.TechnicianProfileId)
            .ToListAsync(ct)).ToHashSet();

        // 6. Resolve all skills dictionary to project skill names
        var skillsMap = await _context.Skills.AsNoTracking()
            .ToDictionaryAsync(s => s.Id, s => s.Name, ct);

        var requiredSet = requiredSkillIds.ToHashSet();
        var recommendations = new List<RecommendedTechnicianDto>();

        foreach (var profile in candidateProfiles)
        {
            var techSkills = profile.Skills.Select(s => s.SkillId).ToHashSet();
            var matchedSkills = requiredSkillIds.Where(rs => techSkills.Contains(rs)).ToList();

            // Skill Eligibility check: if category requires skills, tech must have them
            if (requiredSet.Count > 0 && matchedSkills.Count < requiredSet.Count)
                continue;

            var matchedSkillNames = matchedSkills
                .Select(id => skillsMap.GetValueOrDefault(id, "Unknown Skill"))
                .OrderBy(name => name)
                .ToList();

            var isCampusAuthorized = authorizedSet.Contains(profile.Id);
            var isCurrentlyAssigned = currentlyAssignedTechIds.Contains(profile.Id);
            var user = userMap[profile.UserId.ToString()];
            var activeTickets = workloadMap.GetValueOrDefault(profile.Id, 0);

            // Proximity scoring: Local authorized specialists receive a +50 bonus over cross-campus specialists
            var score = (matchedSkills.Count * 10) - (activeTickets * 2) + (isCampusAuthorized ? 50 : 0);

            recommendations.Add(new RecommendedTechnicianDto(
                profile.Id,
                profile.UserId,
                user.FullName,
                user.Email,
                profile.EmployeeIdentifier,
                activeTickets,
                matchedSkills.Count,
                requiredSet.Count,
                matchedSkillNames,
                IsCampusAuthorized: isCampusAuthorized,
                score,
                IsCurrentlyAssigned: isCurrentlyAssigned));
        }

        // 7. Sort: highest recommendation score first (local authorized specialists top), then lowest active workload
        return recommendations
            .OrderByDescending(r => r.RecommendationScore)
            .ThenBy(r => r.ActiveTicketCount)
            .ThenBy(r => r.FullName)
            .ToList();
    }
}
