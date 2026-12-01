using FixMyCampus.Domain.Enums;

namespace FixMyCampus.Application.DTOs.Categories;

public record CategoryDetailsDto(
    Guid                  Id,
    string                Name,
    string?               Description,
    TicketPriority?       DefaultPriority,
    bool                  IsActive,
    IReadOnlyList<Guid>   RequiredSkillIds,
    DateTimeOffset        CreatedAt,
    DateTimeOffset?       UpdatedAt);

