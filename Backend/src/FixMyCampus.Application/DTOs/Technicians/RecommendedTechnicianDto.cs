namespace FixMyCampus.Application.DTOs.Technicians;

public record RecommendedTechnicianDto(
    Guid                  TechnicianProfileId,
    Guid                  UserId,
    string                FullName,
    string                Email,
    string?               EmployeeIdentifier,
    int                   ActiveTicketCount,
    int                   MatchedSkillCount,
    int                   RequiredSkillCount,
    IReadOnlyList<string> MatchedSkillNames,
    bool                  IsCampusAuthorized,
    int                   RecommendationScore,
    bool                  IsCurrentlyAssigned = false);
