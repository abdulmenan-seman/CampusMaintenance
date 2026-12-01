using FixMyCampus.Application.DTOs.Common;
using FixMyCampus.Application.DTOs.Skills;
using FixMyCampus.Application.Interfaces.Skills;
using FixMyCampus.Domain.Entities;
using FixMyCampus.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FixMyCampus.Infrastructure.Services;

public class SkillService(ApplicationDbContext context) : ISkillService
{
    private readonly ApplicationDbContext _context = context;

    public async Task<SkillDetailsDto> CreateAsync(CreateSkillRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (string.IsNullOrWhiteSpace(request.Name))
            throw new ArgumentException("Skill name is required.", nameof(request));

        var trimmedName = request.Name.Trim();
        var exists = await _context.Skills
            .AnyAsync(s => s.Name.ToLower() == trimmedName.ToLower(), ct);

        if (exists)
            throw new InvalidOperationException($"A skill with the name '{trimmedName}' already exists.");

        var skill = new Skill(trimmedName, request.Description);
        _context.Skills.Add(skill);
        await _context.SaveChangesAsync(ct);

        return MapToDetails(skill);
    }

    public async Task<SkillDetailsDto> GetByIdAsync(Guid id, CancellationToken ct)
    {
        var skill = await _context.Skills
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == id, ct);

        if (skill is null)
            throw new KeyNotFoundException($"Skill '{id}' was not found.");

        return MapToDetails(skill);
    }

    public async Task<PaginatedResponse<SkillListDto>> GetAllAsync(int page, int pageSize, CancellationToken ct)
    {
        if (page <= 0)
            throw new ArgumentOutOfRangeException(nameof(page), "Page must be greater than zero.");

        if (pageSize <= 0)
            throw new ArgumentOutOfRangeException(nameof(pageSize), "Page size must be greater than zero.");

        var query = _context.Skills.AsNoTracking().OrderBy(s => s.Name);

        var totalCount = await query.CountAsync(ct);
        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(s => new SkillListDto(s.Id, s.Name, s.IsActive))
            .ToListAsync(ct);

        return new PaginatedResponse<SkillListDto>(items, totalCount, page, pageSize);
    }

    public async Task<SkillDetailsDto> UpdateAsync(Guid id, UpdateSkillRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (string.IsNullOrWhiteSpace(request.Name))
            throw new ArgumentException("Skill name is required.", nameof(request));

        var skill = await _context.Skills.FirstOrDefaultAsync(s => s.Id == id, ct);
        if (skill is null)
            throw new KeyNotFoundException($"Skill '{id}' was not found.");

        var trimmedName = request.Name.Trim();
        var duplicateExists = await _context.Skills
            .AnyAsync(s => s.Id != id && s.Name.ToLower() == trimmedName.ToLower(), ct);

        if (duplicateExists)
            throw new InvalidOperationException($"A skill with the name '{trimmedName}' already exists.");

        skill.UpdateDetails(trimmedName, request.Description);
        await _context.SaveChangesAsync(ct);

        return MapToDetails(skill);
    }

    public async Task ActivateAsync(Guid id, CancellationToken ct)
    {
        var skill = await _context.Skills.FirstOrDefaultAsync(s => s.Id == id, ct);
        if (skill is null)
            throw new KeyNotFoundException($"Skill '{id}' was not found.");

        skill.Activate();
        await _context.SaveChangesAsync(ct);
    }

    public async Task DeactivateAsync(Guid id, CancellationToken ct)
    {
        var skill = await _context.Skills.FirstOrDefaultAsync(s => s.Id == id, ct);
        if (skill is null)
            throw new KeyNotFoundException($"Skill '{id}' was not found.");

        skill.Deactivate();
        await _context.SaveChangesAsync(ct);
    }

    private static SkillDetailsDto MapToDetails(Skill skill) =>
        new(skill.Id, skill.Name, skill.Description, skill.IsActive, skill.CreatedAt, skill.UpdatedAt);
}
