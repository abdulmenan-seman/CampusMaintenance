using FixMyCampus.Application.DTOs.Common;
using FixMyCampus.Application.DTOs.Maintenance;
using FixMyCampus.Application.DTOs.Technicians;

namespace FixMyCampus.Application.Interfaces.Technicians;

public interface ITechnicianService
{
    Task<TechnicianDetailsDto> CreateAsync(CreateTechnicianProfileRequest request, CancellationToken ct);
    Task<TechnicianDetailsDto> GetByIdAsync(Guid id, CancellationToken ct);
    Task<PaginatedResponse<TechnicianListDto>> GetAllAsync(int page, int pageSize, Guid? campusId = null, string? requestingUserId = null, CancellationToken ct = default);
    Task<TechnicianDetailsDto> UpdateAsync(Guid id, UpdateTechnicianProfileRequest request, CancellationToken ct);
    Task AddSkillAsync(Guid technicianId, Guid skillId, CancellationToken ct);
    Task RemoveSkillAsync(Guid technicianId, Guid skillId, CancellationToken ct);
    Task SyncSkillsAsync(Guid technicianId, IEnumerable<Guid> skillIds, CancellationToken ct);
    Task AuthorizeCampusAsync(Guid technicianId, AuthorizeTechnicianCampusRequest request, string authorizedByUserId, CancellationToken ct);
    Task RevokeCampusAsync(Guid technicianId, Guid campusId, string revokedByUserId, CancellationToken ct);
    Task SyncCampusesAsync(Guid technicianId, IEnumerable<Guid> campusIds, string authorizedByUserId, CancellationToken ct);
    Task ActivateAsync(Guid id, CancellationToken ct);
    Task DeactivateAsync(Guid id, CancellationToken ct);

    // ── Phase 5: Technician Active Dashboard (Spec §13.7) ──────────────────────
    Task<IReadOnlyList<TechnicianAssignmentSummaryDto>> GetMyAssignmentsAsync(string technicianUserId, CancellationToken ct);
    Task<TechnicianDetailsDto> GetByUserIdAsync(string userId, CancellationToken ct);
}

