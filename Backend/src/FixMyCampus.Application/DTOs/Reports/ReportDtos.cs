using FixMyCampus.Application.DTOs.Tickets;
using FixMyCampus.Domain.Enums;

namespace FixMyCampus.Application.DTOs.Reports;

public record TicketReportQuery(
    DateTimeOffset? FromDate = null,
    DateTimeOffset? ToDate = null,
    Guid? CampusId = null,
    Guid? BuildingId = null,
    Guid? CategoryId = null,
    TicketPriority? Priority = null,
    TicketStatus? Status = null);

public record TicketReportDto(
    int TotalCount,
    Dictionary<string, int> ByStatus,
    Dictionary<string, int> ByPriority,
    Dictionary<string, int> ByCategory,
    IReadOnlyList<TicketListDto> Items);

public record SlaReportQuery(
    DateTimeOffset? FromDate = null,
    DateTimeOffset? ToDate = null,
    Guid? CampusId = null);

public record SlaComplianceReportDto(
    int TotalEvaluated,
    int MetSlaCount,
    int BreachedCount,
    double CompliancePercentage,
    double? AverageResolutionHours);

public record TechnicianPerformanceReportDto(
    Guid TechnicianId,
    string FullName,
    string EmployeeId,
    int CompletedTickets,
    int InProgressTickets,
    double? AverageCompletionHours);

public record CampusComparisonReportDto(
    Guid CampusId,
    string CampusName,
    int TotalTickets,
    int ResolvedTickets,
    int BreachedTickets,
    double CompliancePercentage);
