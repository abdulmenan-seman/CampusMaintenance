using FixMyCampus.Application.DTOs.Common;
using FixMyCampus.Application.DTOs.Sla;

namespace FixMyCampus.Application.Interfaces.Sla;

public interface ISlaService
{
    Task<PaginatedResponse<SlaPolicyDto>> GetPoliciesAsync(
        int page = 1,
        int pageSize = 20,
        CancellationToken ct = default);

    Task<SlaPolicyDto> GetPolicyByIdAsync(Guid id, CancellationToken ct = default);

    Task<SlaPolicyDto> CreatePolicyAsync(CreateSlaPolicyRequest request, CancellationToken ct = default);

    Task<SlaPolicyDto> UpdatePolicyAsync(Guid id, UpdateSlaPolicyRequest request, CancellationToken ct = default);

    Task DeletePolicyAsync(Guid id, CancellationToken ct = default);
}
