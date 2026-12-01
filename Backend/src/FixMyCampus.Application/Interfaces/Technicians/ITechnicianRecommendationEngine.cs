using FixMyCampus.Application.DTOs.Technicians;

namespace FixMyCampus.Application.Interfaces.Technicians;

public interface ITechnicianRecommendationEngine
{
    Task<IReadOnlyList<RecommendedTechnicianDto>> GetRecommendationsForTicketAsync(
        Guid ticketId,
        CancellationToken ct = default);

    Task<IReadOnlyList<RecommendedTechnicianDto>> GetRecommendationsForTicketAsync(
        Guid ticketId,
        bool includeCrossCampus,
        CancellationToken ct = default);
}
