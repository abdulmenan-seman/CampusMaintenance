using FixMyCampus.Application.DTOs.Maintenance;
using FixMyCampus.Application.DTOs.Tickets;

namespace FixMyCampus.Application.DTOs.Dashboard;

public record ReporterDashboardDto(
    int TotalSubmitted,
    int AwaitingReview,
    int InProgress,
    int Resolved,
    int Rejected,
    int UnreadNotificationCount,
    IReadOnlyList<TicketListDto> RecentTickets);

public record TechnicianDashboardDto(
    int ActiveAssignmentsCount,
    int CriticalCount,
    int HighCount,
    int InProgressCount,
    int OnHoldCount,
    int PendingVerificationCount,
    IReadOnlyList<TechnicianAssignmentSummaryDto> ActiveAssignments);

public record CampusAdminDashboardDto(
    Guid CampusId,
    string CampusName,
    int TotalTickets,
    Dictionary<string, int> TicketsByStatus,
    Dictionary<string, int> TicketsByPriority,
    int SlaWarningsCount,
    int SlaBreachesCount,
    int ActiveTechniciansCount,
    double? AverageResolutionHours);

public record CentralAdminDashboardDto(
    int TotalTickets,
    Dictionary<string, int> TicketsByCampus,
    Dictionary<string, int> TicketsByStatus,
    Dictionary<string, int> TicketsByPriority,
    int TotalSlaBreaches,
    int TotalActiveTechnicians);

public record SystemAdminDashboardDto(
    int TotalUsers,
    int ActiveUsers,
    int SuspendedUsers,
    int OutboxQueueLength,
    int OutboxFailedCount,
    IReadOnlyList<AuditEventDto> RecentAuditEvents);

public record AuditEventDto(
    Guid Id,
    Guid? ActorUserId,
    string EventType,
    string? ResourceType,
    Guid? ResourceId,
    string? Details,
    string? IpAddress,
    DateTimeOffset OccurredAtUtc);
