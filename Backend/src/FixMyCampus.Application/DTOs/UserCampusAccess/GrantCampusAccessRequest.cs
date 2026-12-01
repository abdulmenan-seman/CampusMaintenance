using FixMyCampus.Domain.Enums;

namespace FixMyCampus.Application.DTOs.UserCampusAccess;

public record GrantCampusAccessRequest(Guid UserId, Guid CampusId, CampusAccessType AccessType);

