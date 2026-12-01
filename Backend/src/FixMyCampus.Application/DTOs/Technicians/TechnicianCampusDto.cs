using FixMyCampus.Domain.Enums;

namespace FixMyCampus.Application.DTOs.Technicians;

public record TechnicianCampusDto(
    Guid                          Id,
    Guid                          CampusId,
    TechnicianAuthorizationStatus AuthorizationStatus,
    DateTimeOffset                AuthorizedAtUtc,
    DateTimeOffset?               RevokedAtUtc);

