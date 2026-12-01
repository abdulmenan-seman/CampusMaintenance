using FixMyCampus.Domain.Enums;

namespace FixMyCampus.Application.DTOs.Sla;

public record SlaPolicyDto(
    Guid Id,
    string Name,
    TicketPriority Priority,
    Guid? CategoryId,
    Guid? CampusId,
    int ResponseTargetHours,
    int ResolutionTargetHours,
    int WarningThresholdPercentage,
    bool IsActive,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt,
    string? CategoryName = null,
    string? CampusName = null);

public record CreateSlaPolicyRequest(
    string Name,
    TicketPriority Priority,
    int ResponseTargetHours,
    int ResolutionTargetHours,
    int WarningThresholdPercentage = 75,
    Guid? CategoryId = null,
    Guid? CampusId = null);

public record UpdateSlaPolicyRequest(
    string Name,
    int ResponseTargetHours,
    int ResolutionTargetHours,
    int WarningThresholdPercentage,
    Guid? CategoryId = null,
    Guid? CampusId = null);
