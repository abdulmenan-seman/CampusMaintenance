using FixMyCampus.Application.DTOs.Campuses;
using FixMyCampus.Application.Tests.Common;
using FixMyCampus.Domain.Entities;
using FixMyCampus.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;

namespace FixMyCampus.Application.Tests.Services;

public class CampusServiceTests
{
    [Fact]
    public async Task CreateAsync_ValidRequest_CreatesAndReturnsCampusDetails()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var service = new CampusService(context);
        var request = new CreateCampusRequest(
            Name: "Main Campus",
            Code: "MAIN",
            Description: "Primary university campus",
            Address: "123 University Ave",
            TimeZoneId: "UTC");

        // Act
        var result = await service.CreateAsync(request, CancellationToken.None);

        // Assert
        Assert.NotEqual(Guid.Empty, result.Id);
        Assert.Equal("Main Campus", result.Name);
        Assert.Equal("MAIN", result.Code);
        Assert.Equal("UTC", result.TimeZoneId);
        Assert.Equal("Primary university campus", result.Description);
        Assert.Equal("123 University Ave", result.Address);
        Assert.True(result.IsActive);

        var saved = await context.Campuses.FirstOrDefaultAsync(c => c.Id == result.Id);
        Assert.NotNull(saved);
        Assert.Equal("MAIN", saved.Code);
    }

    [Fact]
    public async Task CreateAsync_DuplicateCode_ThrowsInvalidOperationException()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var existing = new Campus("First Campus", "DUPLICATE", "UTC");
        context.Campuses.Add(existing);
        await context.SaveChangesAsync();

        var service = new CampusService(context);
        var request = new CreateCampusRequest(
            Name: "Second Campus",
            Code: "duplicate", // case-insensitive check
            Description: null,
            Address: null,
            TimeZoneId: "UTC");

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.CreateAsync(request, CancellationToken.None));
    }

    [Fact]
    public async Task GetByIdAsync_ExistingCampus_ReturnsDetails()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var campus = new Campus("North Campus", "NORTH", "America/New_York", "North grounds", "456 North Rd");
        context.Campuses.Add(campus);
        await context.SaveChangesAsync();

        var service = new CampusService(context);

        // Act
        var result = await service.GetByIdAsync(campus.Id, CancellationToken.None);

        // Assert
        Assert.Equal(campus.Id, result.Id);
        Assert.Equal("North Campus", result.Name);
        Assert.Equal("NORTH", result.Code);
    }

    [Fact]
    public async Task GetByIdAsync_NonExistentCampus_ThrowsKeyNotFoundException()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var service = new CampusService(context);

        // Act & Assert
        await Assert.ThrowsAsync<KeyNotFoundException>(() => service.GetByIdAsync(Guid.NewGuid(), CancellationToken.None));
    }

    [Fact]
    public async Task GetAllAsync_ReturnsActiveCampusesPaginated()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var active1 = new Campus("Alpha Campus", "ALPHA", "UTC");
        var active2 = new Campus("Beta Campus", "BETA", "UTC");
        var inactive = new Campus("Gamma Campus", "GAMMA", "UTC");
        inactive.Deactivate();

        context.Campuses.AddRange(active1, active2, inactive);
        await context.SaveChangesAsync();

        var service = new CampusService(context);

        // Act
        var result = await service.GetAllAsync(1, 10, CancellationToken.None);

        // Assert
        Assert.Equal(2, result.TotalCount);
        Assert.Equal(2, result.Items.Count);
        Assert.DoesNotContain(result.Items, c => c.Code == "GAMMA");
    }

    [Fact]
    public async Task UpdateAsync_ValidRequest_UpdatesAndReturnsDetails()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var campus = new Campus("Old Name", "OLD", "UTC");
        context.Campuses.Add(campus);
        await context.SaveChangesAsync();

        var service = new CampusService(context);
        var updateRequest = new UpdateCampusRequest(
            Name: "New Name",
            Code: "NEW",
            Description: "Updated desc",
            Address: "Updated address",
            TimeZoneId: "America/Chicago");

        // Act
        var result = await service.UpdateAsync(campus.Id, updateRequest, CancellationToken.None);

        // Assert
        Assert.Equal("New Name", result.Name);
        Assert.Equal("NEW", result.Code);
        Assert.Equal("America/Chicago", result.TimeZoneId);
        Assert.Equal("Updated desc", result.Description);
        Assert.Equal("Updated address", result.Address);

        var updated = await context.Campuses.FindAsync(campus.Id);
        Assert.NotNull(updated);
        Assert.Equal("New Name", updated.Name);
    }

    [Fact]
    public async Task UpdateAsync_DuplicateCodeWithDifferentCampus_ThrowsInvalidOperationException()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var campus1 = new Campus("Campus One", "C1", "UTC");
        var campus2 = new Campus("Campus Two", "C2", "UTC");
        context.Campuses.AddRange(campus1, campus2);
        await context.SaveChangesAsync();

        var service = new CampusService(context);
        var updateRequest = new UpdateCampusRequest(
            Name: "Campus One Updated",
            Code: "C2",
            Description: null,
            Address: null,
            TimeZoneId: "UTC");

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.UpdateAsync(campus1.Id, updateRequest, CancellationToken.None));
    }

    [Fact]
    public async Task DeactivateAsync_And_ActivateAsync_TogglesIsActive()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var campus = new Campus("Campus", "CAMPUS", "UTC");
        context.Campuses.Add(campus);
        await context.SaveChangesAsync();

        var service = new CampusService(context);

        // Act - Deactivate
        await service.DeactivateAsync(campus.Id, CancellationToken.None);
        var deactivated = await context.Campuses.FindAsync(campus.Id);
        Assert.NotNull(deactivated);
        Assert.False(deactivated.IsActive);

        // Act - Activate
        await service.ActivateAsync(campus.Id, CancellationToken.None);
        var activated = await context.Campuses.FindAsync(campus.Id);
        Assert.NotNull(activated);
        Assert.True(activated.IsActive);
    }
}
