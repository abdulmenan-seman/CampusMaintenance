using FixMyCampus.Application.DTOs.Categories;
using FixMyCampus.Application.DTOs.Common;

namespace FixMyCampus.Application.Interfaces.Categories;

public interface ICategoryService
{
    Task<CategoryDetailsDto> CreateAsync(CreateCategoryRequest request, CancellationToken ct);
    Task<CategoryDetailsDto> GetByIdAsync(Guid id, CancellationToken ct);
    Task<PaginatedResponse<CategoryListDto>> GetAllAsync(int page, int pageSize, CancellationToken ct);
    Task<CategoryDetailsDto> UpdateAsync(Guid id, UpdateCategoryRequest request, CancellationToken ct);
    Task AddRequiredSkillAsync(Guid categoryId, Guid skillId, CancellationToken ct);
    Task RemoveRequiredSkillAsync(Guid categoryId, Guid skillId, CancellationToken ct);
    Task ActivateAsync(Guid id, CancellationToken ct);
    Task DeactivateAsync(Guid id, CancellationToken ct);
}

