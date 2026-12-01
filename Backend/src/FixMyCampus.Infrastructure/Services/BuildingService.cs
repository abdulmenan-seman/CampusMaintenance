using FixMyCampus.Application.DTOs.Buildings;
using FixMyCampus.Application.DTOs.Common;
using FixMyCampus.Application.Interfaces.Buildings;
using FixMyCampus.Domain.Entities;
using FixMyCampus.Domain.ValueObjects;
using FixMyCampus.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FixMyCampus.Infrastructure.Services;

public class BuildingService(ApplicationDbContext context) : IBuildingService
{
    private readonly ApplicationDbContext _context = context;

    public async Task<BuildingDetailsDto> CreateAsync(CreateBuildingRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);

        var campusExists = await _context.Campuses
            .AsNoTracking()
            .AnyAsync(c => c.Id == request.CampusId && c.IsActive, ct);

        if (!campusExists)
            throw new KeyNotFoundException($"Campus '{request.CampusId}' was not found or is inactive.");

        GeoLocation? coordinates = null;
        if (request.Latitude.HasValue && request.Longitude.HasValue)
            coordinates = new GeoLocation(request.Latitude.Value, request.Longitude.Value);

        var building = new Building(
            request.CampusId,
            request.Name,
            request.Code,
            request.Description,
            request.Location,
            coordinates);

        _context.Buildings.Add(building);
        await _context.SaveChangesAsync(ct);

        return MapToDetails(building);
    }

    public async Task<BuildingDetailsDto> GetByIdAsync(Guid id, CancellationToken ct)
    {
        var building = await _context.Buildings
            .AsNoTracking()
            .FirstOrDefaultAsync(b => b.Id == id, ct);

        if (building is null)
            throw new KeyNotFoundException($"Building '{id}' was not found.");

        return MapToDetails(building);
    }

    public async Task<PaginatedResponse<BuildingListDto>> GetByCampusAsync(Guid campusId, int page, int pageSize, CancellationToken ct)
    {
        if (page <= 0)
            throw new ArgumentOutOfRangeException(nameof(page), "Page must be greater than zero.");

        if (pageSize <= 0)
            throw new ArgumentOutOfRangeException(nameof(pageSize), "Page size must be greater than zero.");

        var query = _context.Buildings
            .AsNoTracking()
            .Where(b => b.CampusId == campusId && b.IsActive)
            .OrderBy(b => b.Name)
            .AsQueryable();

        var totalCount = await query.CountAsync(ct);

        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(b => new BuildingListDto(b.Id, b.CampusId, b.Name, b.Code, b.IsActive))
            .ToListAsync(ct);

        return new PaginatedResponse<BuildingListDto>(items, totalCount, page, pageSize);
    }

    public async Task<BuildingDetailsDto> UpdateAsync(Guid id, UpdateBuildingRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);

        var building = await _context.Buildings.FirstOrDefaultAsync(b => b.Id == id, ct);
        if (building is null)
            throw new KeyNotFoundException($"Building '{id}' was not found.");

        GeoLocation? coordinates = null;
        if (request.Latitude.HasValue && request.Longitude.HasValue)
            coordinates = new GeoLocation(request.Latitude.Value, request.Longitude.Value);

        building.UpdateDetails(request.Name, request.Code, request.Description, request.Location, coordinates);
        await _context.SaveChangesAsync(ct);

        return MapToDetails(building);
    }

    public async Task ActivateAsync(Guid id, CancellationToken ct)
    {
        var building = await _context.Buildings.FirstOrDefaultAsync(b => b.Id == id, ct);
        if (building is null)
            throw new KeyNotFoundException($"Building '{id}' was not found.");

        building.Activate();
        await _context.SaveChangesAsync(ct);
    }

    public async Task DeactivateAsync(Guid id, CancellationToken ct)
    {
        var building = await _context.Buildings.FirstOrDefaultAsync(b => b.Id == id, ct);
        if (building is null)
            throw new KeyNotFoundException($"Building '{id}' was not found.");

        building.Deactivate();
        await _context.SaveChangesAsync(ct);
    }

    private static BuildingDetailsDto MapToDetails(Building building)
        => new(
            building.Id,
            building.CampusId,
            building.Name,
            building.Code,
            building.Description,
            building.Location,
            building.Coordinates?.Latitude,
            building.Coordinates?.Longitude,
            building.IsActive,
            building.CreatedAt,
            building.UpdatedAt);
}

