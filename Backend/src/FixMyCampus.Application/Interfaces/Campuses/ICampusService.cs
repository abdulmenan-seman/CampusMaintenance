using FixMyCampus.Application.DTOs.Campuses;
using FixMyCampus.Application.DTOs.Common;

namespace FixMyCampus.Application.Interfaces.Campuses;

public interface ICampusService
{
    Task<CampusDetailsDto> CreateAsync(CreateCampusRequest request, CancellationToken ct);
    Task<CampusDetailsDto> GetByIdAsync(Guid id, CancellationToken ct);
    Task<PaginatedResponse<CampusListDto>> GetAllAsync(int page, int pageSize, CancellationToken ct);
    Task<CampusDetailsDto> UpdateAsync(Guid id, UpdateCampusRequest request, CancellationToken ct);
    Task ActivateAsync(Guid id, CancellationToken ct);
    Task DeactivateAsync(Guid id, CancellationToken ct);
    Task<IEnumerable<CampusListDto>> GetAuthorizedCampusesForUserAsync(string userId, CancellationToken ct);
}

