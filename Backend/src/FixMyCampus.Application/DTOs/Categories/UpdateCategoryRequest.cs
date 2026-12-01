using FixMyCampus.Domain.Enums;

namespace FixMyCampus.Application.DTOs.Categories;

public record UpdateCategoryRequest(
    string          Name,
    string?         Description,
    TicketPriority? DefaultPriority);

