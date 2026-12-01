using FixMyCampus.Domain.Enums;

namespace FixMyCampus.Application.DTOs.UserCampusAccess;

public record UserCampusAccessDto(
    Guid Id,
    Guid UserId,
    Guid CampusId,
    CampusAccessType AccessType,
    bool IsActive,
    Guid GrantedByUserId,
    DateTimeOffset GrantedAtUtc,
    DateTimeOffset? RevokedAtUtc);

