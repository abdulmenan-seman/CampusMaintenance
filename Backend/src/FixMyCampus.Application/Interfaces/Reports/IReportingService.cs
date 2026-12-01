using FixMyCampus.Application.DTOs.Reports;

namespace FixMyCampus.Application.Interfaces.Reports;

public interface IReportingService
{
    Task<TicketReportDto> GetTicketReportAsync(TicketReportQuery query, string requestingUserId, CancellationToken ct = default);

    Task<SlaComplianceReportDto> GetSlaReportAsync(SlaReportQuery query, string requestingUserId, CancellationToken ct = default);

    Task<IReadOnlyList<TechnicianPerformanceReportDto>> GetTechnicianPerformanceReportAsync(
        DateTimeOffset? fromDate,
        DateTimeOffset? toDate,
        Guid? campusId,
        string requestingUserId,
        CancellationToken ct = default);

    Task<IReadOnlyList<CampusComparisonReportDto>> GetCampusComparisonReportAsync(
        DateTimeOffset? fromDate,
        DateTimeOffset? toDate,
        string requestingUserId,
        CancellationToken ct = default);
}
