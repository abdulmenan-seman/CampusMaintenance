using FixMyCampus.Application.DTOs.Campuses;
using FixMyCampus.Application.DTOs.Common;
using FixMyCampus.Application.Interfaces.Campuses;
using FixMyCampus.Domain.Constants;
using FixMyCampus.Domain.Entities;
using FixMyCampus.Domain.Enums;
using FixMyCampus.Infrastructure.Identity;
using FixMyCampus.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace FixMyCampus.Infrastructure.Services;

public class CampusService(
    ApplicationDbContext context,
    UserManager<ApplicationUser>? userManager = null) : ICampusService
{
    private readonly ApplicationDbContext _context = context;
    private readonly UserManager<ApplicationUser>? _userManager = userManager;

    public async Task<CampusDetailsDto> CreateAsync(CreateCampusRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);

        var normalizedCode = request.Code.Trim();
        var codeToCheck = normalizedCode.ToUpperInvariant();
        var exists = await _context.Campuses
            .AsNoTracking()
            .AnyAsync(c => c.Code == codeToCheck, ct);

        if (exists)
            throw new InvalidOperationException($"Campus code '{normalizedCode}' already exists.");

        var campus = new Campus(request.Name, codeToCheck, request.TimeZoneId, request.Description, request.Address);

        _context.Campuses.Add(campus);
        await _context.SaveChangesAsync(ct);

        return MapToDetails(campus);
    }

    public async Task<CampusDetailsDto> GetByIdAsync(Guid id, CancellationToken ct)
    {
        var campus = await _context.Campuses
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == id, ct);

        if (campus is null)
            throw new KeyNotFoundException($"Campus '{id}' was not found.");

        return MapToDetails(campus);
    }

    public async Task<PaginatedResponse<CampusListDto>> GetAllAsync(int page, int pageSize, CancellationToken ct)
    {
        ValidatePaging(page, pageSize);

        var query = _context.Campuses
            .AsNoTracking()
            .Where(c => c.IsActive)
            .OrderBy(c => c.Name)
            .AsQueryable();

        var totalCount = await query.CountAsync(ct);

        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(c => new CampusListDto(c.Id, c.Name, c.Code, c.IsActive))
            .ToListAsync(ct);

        return new PaginatedResponse<CampusListDto>(items, totalCount, page, pageSize);
    }

    public async Task<CampusDetailsDto> UpdateAsync(Guid id, UpdateCampusRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);

        var campus = await _context.Campuses.FirstOrDefaultAsync(c => c.Id == id, ct);
        if (campus is null)
            throw new KeyNotFoundException($"Campus '{id}' was not found.");

        var normalizedCode = request.Code.Trim();
        var codeToCheck = normalizedCode.ToUpperInvariant();
        var duplicateExists = await _context.Campuses
            .AsNoTracking()
            .AnyAsync(c => c.Id != id && c.Code == codeToCheck, ct);

        if (duplicateExists)
            throw new InvalidOperationException($"Campus code '{normalizedCode}' already exists.");

        campus.UpdateDetails(request.Name, codeToCheck, request.TimeZoneId, request.Description, request.Address);
        await _context.SaveChangesAsync(ct);

        return MapToDetails(campus);
    }

    public async Task ActivateAsync(Guid id, CancellationToken ct)
    {
        var campus = await _context.Campuses.FirstOrDefaultAsync(c => c.Id == id, ct);
        if (campus is null)
            throw new KeyNotFoundException($"Campus '{id}' was not found.");

        campus.Activate();
        await _context.SaveChangesAsync(ct);
    }

    public async Task DeactivateAsync(Guid id, CancellationToken ct)
    {
        var campus = await _context.Campuses.FirstOrDefaultAsync(c => c.Id == id, ct);
        if (campus is null)
            throw new KeyNotFoundException($"Campus '{id}' was not found.");

        campus.Deactivate();
        await _context.SaveChangesAsync(ct);
    }

    public async Task<IEnumerable<CampusListDto>> GetAuthorizedCampusesForUserAsync(string userId, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(userId) || !Guid.TryParse(userId, out var userGuid))
            return [];

        bool isGlobalAdmin = false;
        if (_userManager is not null)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user is not null)
            {
                isGlobalAdmin = await _userManager.IsInRoleAsync(user, AppRoles.SystemAdmin)
                    || await _userManager.IsInRoleAsync(user, AppRoles.CentralAdmin);
            }
        }

        if (isGlobalAdmin)
        {
            return await _context.Campuses
                .AsNoTracking()
                .Where(c => c.IsActive)
                .OrderBy(c => c.Name)
                .Select(c => new CampusListDto(c.Id, c.Name, c.Code, c.IsActive))
                .ToListAsync(ct);
        }

        // 1. Campus Admin & Staff operational access grants (§15.6, §20.3)
        var adminCampusIds = await _context.UserCampusAccesses
            .AsNoTracking()
            .Where(a => a.UserId == userGuid && a.IsActive && a.RevokedAtUtc == null)
            .Select(a => a.CampusId)
            .ToListAsync(ct);

        // 2. Technician authorizations (if technician profile exists)
        var techProfile = await _context.TechnicianProfiles
            .AsNoTracking()
            .FirstOrDefaultAsync(tp => tp.UserId == userGuid && tp.IsActive, ct);

        List<Guid> techCampusIds = [];
        if (techProfile is not null)
        {
            techCampusIds = await _context.TechnicianCampuses
                .AsNoTracking()
                .Where(tc => tc.TechnicianProfileId == techProfile.Id && tc.AuthorizationStatus == TechnicianAuthorizationStatus.Active)
                .Select(tc => tc.CampusId)
                .ToListAsync(ct);
        }

        var allAuthorizedCampusIds = adminCampusIds.Concat(techCampusIds).Distinct().ToList();

        if (allAuthorizedCampusIds.Count == 0)
        {
            return [];
        }

        return await _context.Campuses
            .AsNoTracking()
            .Where(c => c.IsActive && allAuthorizedCampusIds.Contains(c.Id))
            .OrderBy(c => c.Name)
            .Select(c => new CampusListDto(c.Id, c.Name, c.Code, c.IsActive))
            .ToListAsync(ct);
    }

    private static void ValidatePaging(int page, int pageSize)
    {
        if (page <= 0)
            throw new ArgumentOutOfRangeException(nameof(page), "Page must be greater than zero.");

        if (pageSize <= 0)
            throw new ArgumentOutOfRangeException(nameof(pageSize), "Page size must be greater than zero.");
    }

    private static CampusDetailsDto MapToDetails(Campus campus)
        => new(
            campus.Id,
            campus.Name,
            campus.Code,
            campus.Description,
            campus.Address,
            campus.TimeZoneId,
            campus.IsActive,
            campus.CreatedAt,
            campus.UpdatedAt);
}

