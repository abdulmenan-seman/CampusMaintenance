using FixMyCampus.Application.DTOs.Common;
using FixMyCampus.Application.DTOs.UserCampusAccess;
using FixMyCampus.Application.Interfaces.UserCampusAccess;
using FixMyCampus.Domain.Entities;
using FixMyCampus.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FixMyCampus.Infrastructure.Services;

public class UserCampusAccessService(ApplicationDbContext context) : IUserCampusAccessService
{
    public async Task<UserCampusAccessDto> GrantAsync(GrantCampusAccessRequest request, string grantedByUserId, CancellationToken ct)
    {
        if (request.UserId == Guid.Empty)
            throw new ArgumentException("UserId cannot be empty.", nameof(request));

        if (request.CampusId == Guid.Empty)
            throw new ArgumentException("CampusId cannot be empty.", nameof(request));

        if (!Guid.TryParse(grantedByUserId, out var grantedByGuid) || grantedByGuid == Guid.Empty)
            throw new ArgumentException("Invalid grantedByUserId.", nameof(grantedByUserId));

        var campusExists = await context.Campuses.AnyAsync(c => c.Id == request.CampusId, ct);
        if (!campusExists)
            throw new KeyNotFoundException($"Campus '{request.CampusId}' not found.");

        var existingActive = await context.UserCampusAccesses
            .FirstOrDefaultAsync(u => u.UserId == request.UserId && u.CampusId == request.CampusId && u.IsActive, ct);

        if (existingActive is not null)
            throw new InvalidOperationException($"User '{request.UserId}' already has active access to campus '{request.CampusId}'.");

        var access = new UserCampusAccess(
            request.UserId,
            request.CampusId,
            request.AccessType,
            grantedByGuid,
            DateTimeOffset.UtcNow);

        context.UserCampusAccesses.Add(access);
        await context.SaveChangesAsync(ct);

        return ToDto(access);
    }

    public async Task<UserCampusAccessDto> GetByIdAsync(Guid id, CancellationToken ct)
    {
        var access = await context.UserCampusAccesses.AsNoTracking().FirstOrDefaultAsync(u => u.Id == id, ct)
            ?? throw new KeyNotFoundException($"Campus access grant '{id}' not found.");

        return ToDto(access);
    }

    public async Task<PaginatedResponse<UserCampusAccessListDto>> GetByUserAsync(string userId, int page, int pageSize, CancellationToken ct)
    {
        if (!Guid.TryParse(userId, out var userGuid))
            throw new ArgumentException("Invalid userId.", nameof(userId));

        var query = context.UserCampusAccesses.AsNoTracking().Where(u => u.UserId == userGuid);
        var total = await query.CountAsync(ct);

        var items = await (from u in query
                           join c in context.Campuses.AsNoTracking() on u.CampusId equals c.Id into campGroup
                           from c in campGroup.DefaultIfEmpty()
                           orderby u.GrantedAtUtc descending
                           select new UserCampusAccessListDto(
                               u.Id,
                               u.UserId,
                               u.CampusId,
                               u.AccessType,
                               u.IsActive,
                               u.GrantedAtUtc,
                               u.RevokedAtUtc,
                               c != null ? c.Name : null,
                               c != null ? c.Code : null))
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return new PaginatedResponse<UserCampusAccessListDto>(items, total, page, pageSize);
    }

    public async Task RevokeAsync(Guid id, string revokedByUserId, CancellationToken ct)
    {
        var access = await context.UserCampusAccesses.FirstOrDefaultAsync(u => u.Id == id, ct)
            ?? throw new KeyNotFoundException($"Campus access grant '{id}' not found.");

        access.Revoke(DateTimeOffset.UtcNow);
        await context.SaveChangesAsync(ct);
    }

    public async Task ReactivateAsync(Guid id, CancellationToken ct)
    {
        var access = await context.UserCampusAccesses.FirstOrDefaultAsync(u => u.Id == id, ct)
            ?? throw new KeyNotFoundException($"Campus access grant '{id}' not found.");

        access.Reactivate();
        await context.SaveChangesAsync(ct);
    }

    private static UserCampusAccessDto ToDto(UserCampusAccess access) =>
        new(
            access.Id,
            access.UserId,
            access.CampusId,
            access.AccessType,
            access.IsActive,
            access.GrantedByUserId,
            access.GrantedAtUtc,
            access.RevokedAtUtc);
}
