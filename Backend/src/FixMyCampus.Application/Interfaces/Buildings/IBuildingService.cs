using FixMyCampus.Application.DTOs.Buildings;
using FixMyCampus.Application.DTOs.Common;

namespace FixMyCampus.Application.Interfaces.Buildings;

public interface IBuildingService
{
    Task<BuildingDetailsDto> CreateAsync(CreateBuildingRequest request, CancellationToken ct);
    Task<BuildingDetailsDto> GetByIdAsync(Guid id, CancellationToken ct);
    Task<PaginatedResponse<BuildingListDto>> GetByCampusAsync(Guid campusId, int page, int pageSize, CancellationToken ct);
    Task<BuildingDetailsDto> UpdateAsync(Guid id, UpdateBuildingRequest request, CancellationToken ct);
    Task ActivateAsync(Guid id, CancellationToken ct);
    Task DeactivateAsync(Guid id, CancellationToken ct);
}

