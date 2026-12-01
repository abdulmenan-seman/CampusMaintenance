using FixMyCampus.Domain.Enums;

namespace FixMyCampus.Application.DTOs.Categories;

public record CreateCategoryRequest(
    string          Name,
    string?         Description,
    TicketPriority? DefaultPriority);

