using FixMyCampus.Application.DTOs.Auth;

namespace FixMyCampus.Application.Interfaces.Auth;

public interface IAuthService
{
    Task<AuthResponse> LoginAsync(LoginRequest request, string ipAddress, CancellationToken ct = default);
    Task<AuthResponse> RefreshAsync(string rawRefreshToken, string ipAddress, CancellationToken ct = default);
    Task RevokeAsync(string rawRefreshToken, string ipAddress, CancellationToken ct = default);
    Task<AuthResponse> ChangePasswordAsync(string userId, ChangePasswordRequest request, string ipAddress, CancellationToken ct = default);
}

