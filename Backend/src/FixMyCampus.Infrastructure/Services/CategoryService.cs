using FixMyCampus.Application.DTOs.Categories;
using FixMyCampus.Application.DTOs.Common;
using FixMyCampus.Application.Interfaces.Categories;
using FixMyCampus.Domain.Entities;
using FixMyCampus.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FixMyCampus.Infrastructure.Services;

public class CategoryService(ApplicationDbContext context) : ICategoryService
{
    private readonly ApplicationDbContext _context = context;

    public async Task<CategoryDetailsDto> CreateAsync(CreateCategoryRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);

        var category = new Category(request.Name, request.Description, request.DefaultPriority);
        _context.Categories.Add(category);
        await _context.SaveChangesAsync(ct);

        return MapToDetails(category);
    }

    public async Task<CategoryDetailsDto> GetByIdAsync(Guid id, CancellationToken ct)
    {
        var category = await _context.Categories
            .AsNoTracking()
            .Include(c => c.RequiredSkills)
            .FirstOrDefaultAsync(c => c.Id == id, ct);

        if (category is null)
            throw new KeyNotFoundException($"Category '{id}' was not found.");

        return MapToDetails(category);
    }

    public async Task<PaginatedResponse<CategoryListDto>> GetAllAsync(int page, int pageSize, CancellationToken ct)
    {
        if (page <= 0)
            throw new ArgumentOutOfRangeException(nameof(page), "Page must be greater than zero.");

        if (pageSize <= 0)
            throw new ArgumentOutOfRangeException(nameof(pageSize), "Page size must be greater than zero.");

        var query = _context.Categories
            .AsNoTracking()
            .Where(c => c.IsActive)
            .OrderBy(c => c.Name)
            .AsQueryable();

        var totalCount = await query.CountAsync(ct);

        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(c => new CategoryListDto(c.Id, c.Name, c.DefaultPriority, c.IsActive))
            .ToListAsync(ct);

        return new PaginatedResponse<CategoryListDto>(items, totalCount, page, pageSize);
    }

    public async Task<CategoryDetailsDto> UpdateAsync(Guid id, UpdateCategoryRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);

        var category = await _context.Categories
            .Include(c => c.RequiredSkills)
            .FirstOrDefaultAsync(c => c.Id == id, ct);

        if (category is null)
            throw new KeyNotFoundException($"Category '{id}' was not found.");

        category.UpdateDetails(request.Name, request.Description, request.DefaultPriority);
        await _context.SaveChangesAsync(ct);

        return MapToDetails(category);
    }

    public async Task AddRequiredSkillAsync(Guid categoryId, Guid skillId, CancellationToken ct)
    {
        var category = await _context.Categories
            .Include(c => c.RequiredSkills)
            .FirstOrDefaultAsync(c => c.Id == categoryId, ct);

        if (category is null)
            throw new KeyNotFoundException($"Category '{categoryId}' was not found.");

        var skillExists = await _context.Skills.AsNoTracking().AnyAsync(s => s.Id == skillId, ct);
        if (!skillExists)
            throw new KeyNotFoundException($"Skill '{skillId}' was not found.");

        category.AddRequiredSkill(skillId);
        await _context.SaveChangesAsync(ct);
    }

    public async Task RemoveRequiredSkillAsync(Guid categoryId, Guid skillId, CancellationToken ct)
    {
        var category = await _context.Categories
            .Include(c => c.RequiredSkills)
            .FirstOrDefaultAsync(c => c.Id == categoryId, ct);

        if (category is null)
            throw new KeyNotFoundException($"Category '{categoryId}' was not found.");

        category.RemoveRequiredSkill(skillId);
        await _context.SaveChangesAsync(ct);
    }

    public async Task ActivateAsync(Guid id, CancellationToken ct)
    {
        var category = await _context.Categories.FirstOrDefaultAsync(c => c.Id == id, ct);
        if (category is null)
            throw new KeyNotFoundException($"Category '{id}' was not found.");

        category.Activate();
        await _context.SaveChangesAsync(ct);
    }

    public async Task DeactivateAsync(Guid id, CancellationToken ct)
    {
        var category = await _context.Categories.FirstOrDefaultAsync(c => c.Id == id, ct);
        if (category is null)
            throw new KeyNotFoundException($"Category '{id}' was not found.");

        category.Deactivate();
        await _context.SaveChangesAsync(ct);
    }

    private static CategoryDetailsDto MapToDetails(Category category)
        => new(
            category.Id,
            category.Name,
            category.Description,
            category.DefaultPriority,
            category.IsActive,
            category.RequiredSkills.Select(cs => cs.SkillId).OrderBy(id => id).ToArray(),
            category.CreatedAt,
            category.UpdatedAt);
}

