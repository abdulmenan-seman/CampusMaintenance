namespace FixMyCampus.Application.DTOs.Tickets;

/// <summary>Reporter-editable fields. Only allowed while ticket is Submitted.</summary>
public record UpdateTicketRequest(
    string  Title,
    string  Description,
    Guid    CampusId,
    Guid    BuildingId,
    string? Room,
    Guid    CategoryId);

