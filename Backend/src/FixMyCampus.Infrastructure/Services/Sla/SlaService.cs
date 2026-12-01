using FixMyCampus.Application.DTOs.Common;
using FixMyCampus.Application.DTOs.Sla;
using FixMyCampus.Application.Interfaces.Sla;
using FixMyCampus.Domain.Entities;
using FixMyCampus.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FixMyCampus.Infrastructure.Services.Sla;

public class SlaService(ApplicationDbContext context) : ISlaService
{
    public async Task<PaginatedResponse<SlaPolicyDto>> GetPoliciesAsync(
        int page = 1,
        int pageSize = 20,
        CancellationToken ct = default)
    {
        var query = context.SlaPolicies.AsNoTracking();
        var total = await query.CountAsync(ct);

        var items = await query
            .OrderBy(sp => sp.Priority)
            .ThenBy(sp => sp.Name)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        var campuses = await context.Campuses.AsNoTracking().ToDictionaryAsync(c => c.Id, c => c.Name, ct);
        var categories = await context.Categories.AsNoTracking().ToDictionaryAsync(c => c.Id, c => c.Name, ct);

        var dtos = items.Select(sp => ToDto(sp, campuses, categories)).ToList();

        return new PaginatedResponse<SlaPolicyDto>(dtos, total, page, pageSize);
    }

    public async Task<SlaPolicyDto> GetPolicyByIdAsync(Guid id, CancellationToken ct = default)
    {
        var policy = await context.SlaPolicies.AsNoTracking().FirstOrDefaultAsync(sp => sp.Id == id, ct)
            ?? throw new KeyNotFoundException($"SLA policy '{id}' was not found.");

        string? campusName = null;
        if (policy.CampusId.HasValue)
        {
            var campus = await context.Campuses.AsNoTracking().FirstOrDefaultAsync(c => c.Id == policy.CampusId.Value, ct);
            campusName = campus?.Name;
        }

        string? categoryName = null;
        if (policy.CategoryId.HasValue)
        {
            var category = await context.Categories.AsNoTracking().FirstOrDefaultAsync(c => c.Id == policy.CategoryId.Value, ct);
            categoryName = category?.Name;
        }

        return new SlaPolicyDto(
            policy.Id,
            policy.Name,
            policy.Priority,
            policy.CategoryId,
            policy.CampusId,
            policy.ResponseTargetHours,
            policy.ResolutionTargetHours,
            policy.WarningThresholdPercentage,
            policy.IsActive,
            policy.CreatedAt,
            policy.UpdatedAt,
            categoryName,
            campusName);
    }

    public async Task<SlaPolicyDto> CreatePolicyAsync(CreateSlaPolicyRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var policy = new SlaPolicy(
            request.Name,
            request.Priority,
            request.ResponseTargetHours,
            request.ResolutionTargetHours,
            request.WarningThresholdPercentage,
            request.CategoryId,
            request.CampusId);

        context.SlaPolicies.Add(policy);
        await context.SaveChangesAsync(ct);

        return ToDto(policy);
    }

    public async Task<SlaPolicyDto> UpdatePolicyAsync(Guid id, UpdateSlaPolicyRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var policy = await context.SlaPolicies.FirstOrDefaultAsync(sp => sp.Id == id, ct)
            ?? throw new KeyNotFoundException($"SLA policy '{id}' was not found.");

        policy.Update(
            request.Name,
            request.ResponseTargetHours,
            request.ResolutionTargetHours,
            request.WarningThresholdPercentage,
            request.CategoryId,
            request.CampusId);

        await context.SaveChangesAsync(ct);

        return ToDto(policy);
    }

    public async Task DeletePolicyAsync(Guid id, CancellationToken ct = default)
    {
        var policy = await context.SlaPolicies.FirstOrDefaultAsync(sp => sp.Id == id, ct)
            ?? throw new KeyNotFoundException($"SLA policy '{id}' was not found.");

        policy.Deactivate();
        await context.SaveChangesAsync(ct);
    }

    private static SlaPolicyDto ToDto(
        SlaPolicy sp,
        IReadOnlyDictionary<Guid, string>? campuses = null,
        IReadOnlyDictionary<Guid, string>? categories = null)
    {
        string? campName = null;
        if (sp.CampusId.HasValue && campuses != null && campuses.TryGetValue(sp.CampusId.Value, out var cn))
            campName = cn;

        string? catName = null;
        if (sp.CategoryId.HasValue && categories != null && categories.TryGetValue(sp.CategoryId.Value, out var ctn))
            catName = ctn;

        return new SlaPolicyDto(
            sp.Id,
            sp.Name,
            sp.Priority,
            sp.CategoryId,
            sp.CampusId,
            sp.ResponseTargetHours,
            sp.ResolutionTargetHours,
            sp.WarningThresholdPercentage,
            sp.IsActive,
            sp.CreatedAt,
            sp.UpdatedAt,
            catName,
            campName);
    }
}
