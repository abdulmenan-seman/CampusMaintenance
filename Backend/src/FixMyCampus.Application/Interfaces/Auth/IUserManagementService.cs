using FixMyCampus.Application.DTOs.Auth;
using FixMyCampus.Domain.Enums;

namespace FixMyCampus.Application.Interfaces.Auth;

public interface IUserManagementService
{
    Task<UserInfoDto> CreateUserAsync(CreateUserRequest request, string requestingUserId, CancellationToken ct = default);
    Task<UserInfoDto> GetUserByIdAsync(string userId, CancellationToken ct = default);
    Task<(IReadOnlyList<UserInfoDto> Items, int TotalCount)> GetUsersAsync(int page, int pageSize, CancellationToken ct = default);
    Task UpdateStatusAsync(string userId, AccountStatus newStatus, CancellationToken ct = default);
    Task AssignRoleAsync(string userId, string role, string requestingUserId, CancellationToken ct = default);
    Task RemoveRoleAsync(string userId, string role, CancellationToken ct = default);
}

