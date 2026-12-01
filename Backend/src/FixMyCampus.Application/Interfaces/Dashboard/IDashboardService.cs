using FixMyCampus.Application.DTOs.Dashboard;

namespace FixMyCampus.Application.Interfaces.Dashboard;

public interface IDashboardService
{
    Task<ReporterDashboardDto> GetReporterDashboardAsync(string userId, CancellationToken ct = default);

    Task<TechnicianDashboardDto> GetTechnicianDashboardAsync(string userId, CancellationToken ct = default);

    Task<CampusAdminDashboardDto> GetCampusAdminDashboardAsync(string userId, Guid? campusId = null, CancellationToken ct = default);

    Task<CentralAdminDashboardDto> GetCentralAdminDashboardAsync(CancellationToken ct = default);

    Task<SystemAdminDashboardDto> GetSystemAdminDashboardAsync(CancellationToken ct = default);
}
