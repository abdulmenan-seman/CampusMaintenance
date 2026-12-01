using FixMyCampus.Application.DTOs.Buildings;
using FixMyCampus.Application.Tests.Common;
using FixMyCampus.Domain.Entities;
using FixMyCampus.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;

namespace FixMyCampus.Application.Tests.Services;

public class BuildingServiceTests
{
    [Fact]
    public async Task CreateAsync_ValidCampus_CreatesBuildingWithCoordinates()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var campus = new Campus("Main Campus", "MAIN", "UTC");
        context.Campuses.Add(campus);
        await context.SaveChangesAsync();

        var service = new BuildingService(context);
        var request = new CreateBuildingRequest(
            campus.Id,
            "Science Hall",
            "SCI",
            "Science and Math",
            "Central Quad",
            40.7128,
            -74.0060);

        // Act
        var result = await service.CreateAsync(request, CancellationToken.None);

        // Assert
        Assert.NotEqual(Guid.Empty, result.Id);
        Assert.Equal("Science Hall", result.Name);
        Assert.Equal("SCI", result.Code);
        Assert.Equal(campus.Id, result.CampusId);
        Assert.Equal(40.7128, result.Latitude);
        Assert.Equal(-74.0060, result.Longitude);
        Assert.True(result.IsActive);

        var saved = await context.Buildings.FirstOrDefaultAsync(b => b.Id == result.Id);
        Assert.NotNull(saved);
        Assert.NotNull(saved.Coordinates);
        Assert.Equal(40.7128, saved.Coordinates.Latitude);
    }

    [Fact]
    public async Task CreateAsync_InactiveOrNonExistentCampus_ThrowsKeyNotFoundException()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var inactiveCampus = new Campus("Old Campus", "OLD", "UTC");
        inactiveCampus.Deactivate();
        context.Campuses.Add(inactiveCampus);
        await context.SaveChangesAsync();

        var service = new BuildingService(context);
        var request = new CreateBuildingRequest(
            inactiveCampus.Id,
            "Hall A",
            "HA",
            null,
            null,
            null,
            null);

        // Act & Assert
        await Assert.ThrowsAsync<KeyNotFoundException>(() => service.CreateAsync(request, CancellationToken.None));
    }

    [Fact]
    public async Task GetByIdAsync_ExistingBuilding_ReturnsDetails()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var campus = new Campus("Main", "MAIN", "UTC");
        context.Campuses.Add(campus);
        var building = new Building(campus.Id, "Library", "LIB", "Main library", "East Wing", null);
        context.Buildings.Add(building);
        await context.SaveChangesAsync();

        var service = new BuildingService(context);

        // Act
        var result = await service.GetByIdAsync(building.Id, CancellationToken.None);

        // Assert
        Assert.Equal(building.Id, result.Id);
        Assert.Equal("Library", result.Name);
        Assert.Equal("LIB", result.Code);
    }

    [Fact]
    public async Task GetByIdAsync_NonExistentBuilding_ThrowsKeyNotFoundException()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var service = new BuildingService(context);

        // Act & Assert
        await Assert.ThrowsAsync<KeyNotFoundException>(() => service.GetByIdAsync(Guid.NewGuid(), CancellationToken.None));
    }

    [Fact]
    public async Task GetByCampusAsync_ReturnsOnlyActiveBuildingsForCampus()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var campus1 = new Campus("Campus 1", "C1", "UTC");
        var campus2 = new Campus("Campus 2", "C2", "UTC");
        context.Campuses.AddRange(campus1, campus2);

        var b1 = new Building(campus1.Id, "Building 1A", "B1A", null, null, null);
        var b2 = new Building(campus1.Id, "Building 1B", "B1B", null, null, null);
        var bInactive = new Building(campus1.Id, "Building Inactive", "BI", null, null, null);
        bInactive.Deactivate();
        var bOther = new Building(campus2.Id, "Building 2A", "B2A", null, null, null);

        context.Buildings.AddRange(b1, b2, bInactive, bOther);
        await context.SaveChangesAsync();

        var service = new BuildingService(context);

        // Act
        var result = await service.GetByCampusAsync(campus1.Id, 1, 10, CancellationToken.None);

        // Assert
        Assert.Equal(2, result.TotalCount);
        Assert.Equal(2, result.Items.Count);
        Assert.Contains(result.Items, b => b.Code == "B1A");
        Assert.Contains(result.Items, b => b.Code == "B1B");
    }

    [Fact]
    public async Task UpdateAsync_UpdatesDetails()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var campus = new Campus("Main", "MAIN", "UTC");
        context.Campuses.Add(campus);
        var building = new Building(campus.Id, "Old Name", "OLD", "Desc", "Loc", null);
        context.Buildings.Add(building);
        await context.SaveChangesAsync();

        var service = new BuildingService(context);
        var updateRequest = new UpdateBuildingRequest(
            "New Name",
            "NEW",
            "New Desc",
            "New Loc",
            37.7749,
            -122.4194);

        // Act
        var result = await service.UpdateAsync(building.Id, updateRequest, CancellationToken.None);

        // Assert
        Assert.Equal("New Name", result.Name);
        Assert.Equal("NEW", result.Code);
        Assert.Equal(37.7749, result.Latitude);
        Assert.Equal(-122.4194, result.Longitude);
    }

    [Fact]
    public async Task DeactivateAsync_And_ActivateAsync_TogglesStatus()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var campus = new Campus("Main", "MAIN", "UTC");
        context.Campuses.Add(campus);
        var building = new Building(campus.Id, "Building", "BLD", null, null, null);
        context.Buildings.Add(building);
        await context.SaveChangesAsync();

        var service = new BuildingService(context);

        // Deactivate
        await service.DeactivateAsync(building.Id, CancellationToken.None);
        var deactivated = await context.Buildings.FindAsync(building.Id);
        Assert.NotNull(deactivated);
        Assert.False(deactivated.IsActive);

        // Activate
        await service.ActivateAsync(building.Id, CancellationToken.None);
        var activated = await context.Buildings.FindAsync(building.Id);
        Assert.NotNull(activated);
        Assert.True(activated.IsActive);
    }
}

