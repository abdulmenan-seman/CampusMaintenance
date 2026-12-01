using FixMyCampus.Domain.Enums;

namespace FixMyCampus.Application.DTOs.Categories;

public record CategoryListDto(
    Guid            Id,
    string          Name,
    TicketPriority? DefaultPriority,
    bool            IsActive);

