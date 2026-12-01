using FixMyCampus.Application.DTOs.Common;
using FixMyCampus.Application.DTOs.Maintenance;
using FixMyCampus.Application.DTOs.Technicians;
using FixMyCampus.Application.Interfaces.Technicians;
using FixMyCampus.Domain.Constants;
using FixMyCampus.Domain.Entities;
using FixMyCampus.Domain.Enums;
using FixMyCampus.Infrastructure.Identity;
using FixMyCampus.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace FixMyCampus.Infrastructure.Services;

public class TechnicianService(
    ApplicationDbContext context,
    UserManager<ApplicationUser>? userManager = null) : ITechnicianService
{
    private readonly ApplicationDbContext _context = context;
    private readonly UserManager<ApplicationUser>? _userManager = userManager;

    public async Task<TechnicianDetailsDto> CreateAsync(CreateTechnicianProfileRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (request.UserId == Guid.Empty)
            throw new ArgumentException("User ID cannot be empty.", nameof(request));

        if (_userManager is not null)
        {
            var user = await _userManager.FindByIdAsync(request.UserId.ToString());
            if (user is null)
                throw new KeyNotFoundException($"User '{request.UserId}' was not found.");

            var isTechnician = await _userManager.IsInRoleAsync(user, AppRoles.Technician);
            if (!isTechnician)
                throw new InvalidOperationException("User must have the Technician role to create a technician profile.");
        }

        var exists = await _context.TechnicianProfiles
            .AnyAsync(t => t.UserId == request.UserId, ct);

        if (exists)
            throw new InvalidOperationException("A technician profile already exists for this user.");

        var profile = new TechnicianProfile(request.UserId, request.EmployeeIdentifier, request.Description);
        _context.TechnicianProfiles.Add(profile);
        await _context.SaveChangesAsync(ct);

        return MapToDetails(profile, []);
    }

    public async Task<TechnicianDetailsDto> GetByIdAsync(Guid id, CancellationToken ct)
    {
        var profile = await _context.TechnicianProfiles
            .Include(t => t.Skills)
            .FirstOrDefaultAsync(t => t.Id == id, ct);

        if (profile is null)
            throw new KeyNotFoundException($"Technician profile '{id}' was not found.");

        var authorizations = await _context.TechnicianCampuses
            .AsNoTracking()
            .Where(tc => tc.TechnicianProfileId == id)
            .Select(tc => new TechnicianCampusDto(
                tc.Id,
                tc.CampusId,
                tc.AuthorizationStatus,
                tc.AuthorizedAtUtc,
                tc.RevokedAtUtc))
            .ToListAsync(ct);

        return MapToDetails(profile, authorizations);
    }

    public async Task<TechnicianDetailsDto> GetByUserIdAsync(string userId, CancellationToken ct)
    {
        if (!Guid.TryParse(userId, out var userGuid))
            throw new ArgumentException("Invalid user ID.", nameof(userId));

        var profile = await _context.TechnicianProfiles
            .Include(t => t.Skills)
            .FirstOrDefaultAsync(t => t.UserId == userGuid, ct);

        if (profile is null)
            throw new KeyNotFoundException($"No technician profile found for user '{userId}'.");

        var authorizations = await _context.TechnicianCampuses
            .AsNoTracking()
            .Where(tc => tc.TechnicianProfileId == profile.Id)
            .Select(tc => new TechnicianCampusDto(
                tc.Id,
                tc.CampusId,
                tc.AuthorizationStatus,
                tc.AuthorizedAtUtc,
                tc.RevokedAtUtc))
            .ToListAsync(ct);

        return MapToDetails(profile, authorizations);
    }

    public async Task<PaginatedResponse<TechnicianListDto>> GetAllAsync(
        int page,
        int pageSize,
        Guid? campusId = null,
        string? requestingUserId = null,
        CancellationToken ct = default)
    {
        if (page <= 0)
            throw new ArgumentOutOfRangeException(nameof(page), "Page must be greater than zero.");

        if (pageSize <= 0)
            throw new ArgumentOutOfRangeException(nameof(pageSize), "Page size must be greater than zero.");

        var query = _context.TechnicianProfiles.AsNoTracking();

        // Enforce campus multi-tenancy isolation for CampusAdmin (§2.4, §3.2, §3.4):
        // If caller is provided and is NOT a global administrator (SystemAdmin/CentralAdmin),
        // only return technicians authorized for the user's permitted campuses.
        if (!string.IsNullOrEmpty(requestingUserId) && Guid.TryParse(requestingUserId, out var adminGuid))
        {
            var isGlobalAdmin = await (
                from ur in _context.UserRoles.AsNoTracking()
                join r in _context.Roles.AsNoTracking() on ur.RoleId equals r.Id
                where ur.UserId == requestingUserId && (r.Name == AppRoles.SystemAdmin || r.Name == AppRoles.CentralAdmin)
                select r.Id
            ).AnyAsync(ct);

            if (!isGlobalAdmin)
            {
                var permittedCampusIds = await _context.UserCampusAccesses.AsNoTracking()
                    .Where(uca => uca.UserId == adminGuid && uca.IsActive)
                    .Select(uca => uca.CampusId)
                    .ToListAsync(ct);

                if (campusId.HasValue)
                {
                    if (!permittedCampusIds.Contains(campusId.Value))
                    {
                        throw new UnauthorizedAccessException($"You do not have administrative authority for campus '{campusId.Value}'.");
                    }

                    var techIdsForCampus = _context.TechnicianCampuses.AsNoTracking()
                        .Where(tc => tc.CampusId == campusId.Value && tc.AuthorizationStatus == TechnicianAuthorizationStatus.Active)
                        .Select(tc => tc.TechnicianProfileId);

                    query = query.Where(t => techIdsForCampus.Contains(t.Id));
                }
                else
                {
                    var techIdsForMyCampuses = _context.TechnicianCampuses.AsNoTracking()
                        .Where(tc => permittedCampusIds.Contains(tc.CampusId) && tc.AuthorizationStatus == TechnicianAuthorizationStatus.Active)
                        .Select(tc => tc.TechnicianProfileId);

                    query = query.Where(t => techIdsForMyCampuses.Contains(t.Id));
                }
            }
            else if (campusId.HasValue)
            {
                var techIdsForCampus = _context.TechnicianCampuses.AsNoTracking()
                    .Where(tc => tc.CampusId == campusId.Value && tc.AuthorizationStatus == TechnicianAuthorizationStatus.Active)
                    .Select(tc => tc.TechnicianProfileId);

                query = query.Where(t => techIdsForCampus.Contains(t.Id));
            }
        }
        else if (campusId.HasValue)
        {
            var techIdsForCampus = _context.TechnicianCampuses.AsNoTracking()
                .Where(tc => tc.CampusId == campusId.Value && tc.AuthorizationStatus == TechnicianAuthorizationStatus.Active)
                .Select(tc => tc.TechnicianProfileId);

            query = query.Where(t => techIdsForCampus.Contains(t.Id));
        }

        query = query.OrderBy(t => t.CreatedAt);

        var totalCount = await query.CountAsync(ct);
        var profiles = await query
            .Include(t => t.Skills)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        if (profiles.Count == 0)
            return new PaginatedResponse<TechnicianListDto>([], totalCount, page, pageSize);

        var profileIds = profiles.Select(p => p.Id).ToList();
        var userIds = profiles.Select(p => p.UserId.ToString()).Distinct().ToList();

        var userMap = await _context.Users.AsNoTracking()
            .Where(u => userIds.Contains(u.Id))
            .ToDictionaryAsync(
                u => u.Id,
                u => new { FullName = $"{u.FirstName} {u.LastName}".Trim(), Email = u.Email ?? string.Empty },
                ct);

        var campusAuthRecords = await _context.TechnicianCampuses.AsNoTracking()
            .Where(tc => profileIds.Contains(tc.TechnicianProfileId) &&
                         tc.AuthorizationStatus == TechnicianAuthorizationStatus.Active)
            .Select(tc => new { tc.TechnicianProfileId, tc.CampusId })
            .ToListAsync(ct);

        var campusAuthMap = campusAuthRecords
            .GroupBy(tc => tc.TechnicianProfileId)
            .ToDictionary(
                g => g.Key,
                g => (IReadOnlyList<Guid>)g.Select(tc => tc.CampusId).ToList());

        var rawWorkloads = await (from ta in _context.TicketAssignments.AsNoTracking()
                                  join t in _context.Tickets.AsNoTracking() on ta.TicketId equals t.Id
                                  where profileIds.Contains(ta.TechnicianProfileId) &&
                                        ta.AssignmentStatus != AssignmentStatus.Ended &&
                                        (t.Status == TicketStatus.Assigned ||
                                         t.Status == TicketStatus.InProgress ||
                                         t.Status == TicketStatus.OnHold)
                                  select new { ta.TechnicianProfileId })
                                 .ToListAsync(ct);

        var workloadMap = rawWorkloads
            .GroupBy(x => x.TechnicianProfileId)
            .ToDictionary(g => g.Key, g => g.Count());

        var items = profiles.Select(p =>
        {
            var user = userMap.GetValueOrDefault(p.UserId.ToString());
            var campuses = campusAuthMap.GetValueOrDefault(p.Id, []);
            var workload = workloadMap.GetValueOrDefault(p.Id, 0);
            var skillIds = (IReadOnlyList<Guid>)p.Skills.Select(s => s.SkillId).ToList();

            return new TechnicianListDto(
                p.Id,
                p.UserId,
                p.EmployeeIdentifier,
                p.IsActive,
                user?.FullName,
                user?.Email,
                skillIds,
                campuses,
                workload);
        }).ToList();

        return new PaginatedResponse<TechnicianListDto>(items, totalCount, page, pageSize);
    }

    public async Task<TechnicianDetailsDto> UpdateAsync(Guid id, UpdateTechnicianProfileRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);

        var profile = await _context.TechnicianProfiles
            .Include(t => t.Skills)
            .FirstOrDefaultAsync(t => t.Id == id, ct);

        if (profile is null)
            throw new KeyNotFoundException($"Technician profile '{id}' was not found.");

        profile.UpdateDetails(request.EmployeeIdentifier, request.Description);
        await _context.SaveChangesAsync(ct);

        var authorizations = await _context.TechnicianCampuses
            .AsNoTracking()
            .Where(tc => tc.TechnicianProfileId == id)
            .Select(tc => new TechnicianCampusDto(
                tc.Id,
                tc.CampusId,
                tc.AuthorizationStatus,
                tc.AuthorizedAtUtc,
                tc.RevokedAtUtc))
            .ToListAsync(ct);

        return MapToDetails(profile, authorizations);
    }

    public async Task AddSkillAsync(Guid technicianId, Guid skillId, CancellationToken ct)
    {
        if (skillId == Guid.Empty)
            throw new ArgumentException("Skill ID cannot be empty.", nameof(skillId));

        var profile = await _context.TechnicianProfiles
            .Include(t => t.Skills)
            .FirstOrDefaultAsync(t => t.Id == technicianId, ct);

        if (profile is null)
            throw new KeyNotFoundException($"Technician profile '{technicianId}' was not found.");

        var skillExists = await _context.Skills.AnyAsync(s => s.Id == skillId, ct);
        if (!skillExists)
            throw new KeyNotFoundException($"Skill '{skillId}' was not found.");

        profile.AddSkill(skillId);
        await _context.SaveChangesAsync(ct);
    }

    public async Task RemoveSkillAsync(Guid technicianId, Guid skillId, CancellationToken ct)
    {
        var profile = await _context.TechnicianProfiles
            .Include(t => t.Skills)
            .FirstOrDefaultAsync(t => t.Id == technicianId, ct);

        if (profile is null)
            throw new KeyNotFoundException($"Technician profile '{technicianId}' was not found.");

        profile.RemoveSkill(skillId);
        await _context.SaveChangesAsync(ct);
    }

    public async Task SyncSkillsAsync(Guid technicianId, IEnumerable<Guid> skillIds, CancellationToken ct)
    {
        var profile = await _context.TechnicianProfiles
            .Include(t => t.Skills)
            .FirstOrDefaultAsync(t => t.Id == technicianId, ct)
            ?? throw new KeyNotFoundException($"Technician profile '{technicianId}' was not found.");

        var desired = skillIds.ToHashSet();
        var current = profile.Skills.Select(s => s.SkillId).ToHashSet();

        foreach (var toRemove in current.Except(desired))
        {
            profile.RemoveSkill(toRemove);
        }

        foreach (var toAdd in desired.Except(current))
        {
            profile.AddSkill(toAdd);
        }

        await _context.SaveChangesAsync(ct);
    }

    public async Task AuthorizeCampusAsync(Guid technicianId, AuthorizeTechnicianCampusRequest request, string authorizedByUserId, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (request.CampusId == Guid.Empty)
            throw new ArgumentException("Campus ID cannot be empty.", nameof(request));

        if (!Guid.TryParse(authorizedByUserId, out var authorizedByGuid) || authorizedByGuid == Guid.Empty)
            throw new ArgumentException("AuthorizedBy user ID cannot be empty.", nameof(authorizedByUserId));

        var profileExists = await _context.TechnicianProfiles.AnyAsync(t => t.Id == technicianId, ct);
        if (!profileExists)
            throw new KeyNotFoundException($"Technician profile '{technicianId}' was not found.");

        var campus = await _context.Campuses.AsNoTracking().FirstOrDefaultAsync(c => c.Id == request.CampusId, ct);
        if (campus is null)
            throw new KeyNotFoundException($"Campus '{request.CampusId}' was not found.");

        if (!campus.IsActive)
            throw new InvalidOperationException("Cannot authorize a technician for an inactive campus.");

        var existingGrant = await _context.TechnicianCampuses
            .FirstOrDefaultAsync(tc => tc.TechnicianProfileId == technicianId && tc.CampusId == request.CampusId, ct);

        if (existingGrant is not null)
        {
            if (existingGrant.AuthorizationStatus == TechnicianAuthorizationStatus.Active)
                throw new InvalidOperationException("Technician is already actively authorized for this campus.");

            existingGrant.Reactivate();
        }
        else
        {
            var grant = new TechnicianCampus(technicianId, request.CampusId, authorizedByGuid, DateTimeOffset.UtcNow);
            _context.TechnicianCampuses.Add(grant);
        }

        await _context.SaveChangesAsync(ct);
    }

    public async Task RevokeCampusAsync(Guid technicianId, Guid campusId, string revokedByUserId, CancellationToken ct)
    {
        var grant = await _context.TechnicianCampuses
            .FirstOrDefaultAsync(tc => tc.TechnicianProfileId == technicianId && tc.CampusId == campusId, ct);

        if (grant is null)
            throw new KeyNotFoundException($"Campus authorization not found for technician '{technicianId}' and campus '{campusId}'.");

        grant.Revoke(DateTimeOffset.UtcNow);
        await _context.SaveChangesAsync(ct);
    }

    public async Task SyncCampusesAsync(Guid technicianId, IEnumerable<Guid> campusIds, string authorizedByUserId, CancellationToken ct)
    {
        var profile = await _context.TechnicianProfiles
            .FirstOrDefaultAsync(t => t.Id == technicianId, ct)
            ?? throw new KeyNotFoundException($"Technician profile '{technicianId}' was not found.");

        if (!Guid.TryParse(authorizedByUserId, out var authUserGuid))
            authUserGuid = Guid.Empty;

        var desired = campusIds.ToHashSet();
        var existingRecords = await _context.TechnicianCampuses
            .Where(tc => tc.TechnicianProfileId == technicianId)
            .ToListAsync(ct);

        foreach (var rec in existingRecords)
        {
            if (desired.Contains(rec.CampusId))
            {
                if (rec.AuthorizationStatus != TechnicianAuthorizationStatus.Active)
                {
                    rec.Reactivate();
                }
            }
            else
            {
                if (rec.AuthorizationStatus == TechnicianAuthorizationStatus.Active)
                {
                    rec.Revoke(DateTimeOffset.UtcNow);
                }
            }
        }

        var existingCampusIds = existingRecords.Select(r => r.CampusId).ToHashSet();
        foreach (var toAdd in desired.Except(existingCampusIds))
        {
            _context.TechnicianCampuses.Add(new TechnicianCampus(
                technicianId,
                toAdd,
                authUserGuid,
                DateTimeOffset.UtcNow));
        }

        await _context.SaveChangesAsync(ct);
    }

    public async Task ActivateAsync(Guid id, CancellationToken ct)
    {
        var profile = await _context.TechnicianProfiles.FirstOrDefaultAsync(t => t.Id == id, ct);
        if (profile is null)
            throw new KeyNotFoundException($"Technician profile '{id}' was not found.");

        profile.Activate();
        await _context.SaveChangesAsync(ct);
    }

    public async Task DeactivateAsync(Guid id, CancellationToken ct)
    {
        var profile = await _context.TechnicianProfiles.FirstOrDefaultAsync(t => t.Id == id, ct);
        if (profile is null)
            throw new KeyNotFoundException($"Technician profile '{id}' was not found.");

        profile.Deactivate();
        await _context.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<TechnicianAssignmentSummaryDto>> GetMyAssignmentsAsync(string technicianUserId, CancellationToken ct)
    {
        var userGuid = ParseUserId(technicianUserId, nameof(technicianUserId));
        var techProfile = await _context.TechnicianProfiles
            .FirstOrDefaultAsync(tp => tp.UserId == userGuid, ct)
            ?? throw new KeyNotFoundException($"Technician profile not found for user '{userGuid}'.");

        if (!techProfile.IsActive)
            throw new InvalidOperationException("Technician profile is inactive.");

        var assignments = await (from ta in _context.TicketAssignments
                                 join t in _context.Tickets on ta.TicketId equals t.Id
                                 join c in _context.Campuses on t.CampusId equals c.Id
                                 join b in _context.Buildings on t.BuildingId equals b.Id
                                 where ta.TechnicianProfileId == techProfile.Id
                                    && ta.AssignmentStatus != AssignmentStatus.Ended
                                    && t.Status != TicketStatus.Resolved
                                 orderby ta.AssignedAtUtc descending
                                 select new TechnicianAssignmentSummaryDto(
                                     ta.Id,
                                     t.Id,
                                     t.TicketNumber,
                                     t.Title,
                                     t.Priority,
                                     t.Status,
                                     ta.AssignmentStatus,
                                     c.Name,
                                     b.Name,
                                     t.Room ?? string.Empty,
                                     ta.AssignedAtUtc))
                                 .ToListAsync(ct);

        return assignments;
    }

    private static Guid ParseUserId(string userId, string paramName)
    {
        if (!Guid.TryParse(userId, out var guid) || guid == Guid.Empty)
            throw new ArgumentException($"Invalid user ID format: '{userId}'.", paramName);
        return guid;
    }

    private static TechnicianDetailsDto MapToDetails(
        TechnicianProfile profile,
        IReadOnlyList<TechnicianCampusDto> authorizations) =>
        new(
            profile.Id,
            profile.UserId,
            profile.EmployeeIdentifier,
            profile.Description,
            profile.IsActive,
            profile.Skills.Select(s => s.SkillId).ToList(),
            authorizations,
            profile.CreatedAt,
            profile.UpdatedAt);
}
