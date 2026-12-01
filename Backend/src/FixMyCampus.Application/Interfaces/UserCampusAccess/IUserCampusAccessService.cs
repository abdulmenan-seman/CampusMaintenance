using FixMyCampus.Application.DTOs.Common;
using FixMyCampus.Application.DTOs.UserCampusAccess;

namespace FixMyCampus.Application.Interfaces.UserCampusAccess;

public interface IUserCampusAccessService
{
    Task<UserCampusAccessDto> GrantAsync(GrantCampusAccessRequest request, string grantedByUserId, CancellationToken ct);
    Task<UserCampusAccessDto> GetByIdAsync(Guid id, CancellationToken ct);
    Task<PaginatedResponse<UserCampusAccessListDto>> GetByUserAsync(string userId, int page, int pageSize, CancellationToken ct);
    Task RevokeAsync(Guid id, string revokedByUserId, CancellationToken ct);
    Task ReactivateAsync(Guid id, CancellationToken ct);
}

