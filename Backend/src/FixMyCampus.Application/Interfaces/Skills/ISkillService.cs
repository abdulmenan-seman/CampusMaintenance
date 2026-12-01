using FixMyCampus.Application.DTOs.Common;
using FixMyCampus.Application.DTOs.Skills;

namespace FixMyCampus.Application.Interfaces.Skills;

public interface ISkillService
{
    Task<SkillDetailsDto> CreateAsync(CreateSkillRequest request, CancellationToken ct);
    Task<SkillDetailsDto> GetByIdAsync(Guid id, CancellationToken ct);
    Task<PaginatedResponse<SkillListDto>> GetAllAsync(int page, int pageSize, CancellationToken ct);
    Task<SkillDetailsDto> UpdateAsync(Guid id, UpdateSkillRequest request, CancellationToken ct);
    Task ActivateAsync(Guid id, CancellationToken ct);
    Task DeactivateAsync(Guid id, CancellationToken ct);
}

