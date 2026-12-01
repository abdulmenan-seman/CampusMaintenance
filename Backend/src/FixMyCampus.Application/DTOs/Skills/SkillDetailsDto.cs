namespace FixMyCampus.Application.DTOs.Skills;

public record SkillDetailsDto(
    Guid            Id,
    string          Name,
    string?         Description,
    bool            IsActive,
    DateTimeOffset  CreatedAt,
    DateTimeOffset? UpdatedAt);

