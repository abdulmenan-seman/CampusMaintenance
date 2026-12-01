using FixMyCampus.Domain.Enums;

namespace FixMyCampus.Application.DTOs.UserCampusAccess;

public record UserCampusAccessListDto(
    Guid Id,
    Guid UserId,
    Guid CampusId,
    CampusAccessType AccessType,
    bool IsActive,
    DateTimeOffset? GrantedAtUtc = null,
    DateTimeOffset? RevokedAtUtc = null,
    string? CampusName = null,
    string? CampusCode = null);

