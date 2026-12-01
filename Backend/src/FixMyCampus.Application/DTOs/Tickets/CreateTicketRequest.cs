namespace FixMyCampus.Application.DTOs.Tickets;

public record CreateTicketRequest(
    string  Title,
    string  Description,
    Guid    CampusId,
    Guid    BuildingId,
    string? Room,
    Guid    CategoryId);

