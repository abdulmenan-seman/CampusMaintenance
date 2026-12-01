using FixMyCampus.Application.DTOs.Sla;
using FixMyCampus.Application.Tests.Common;
using FixMyCampus.Domain.Entities;
using FixMyCampus.Domain.Enums;
using FixMyCampus.Infrastructure.Services.Sla;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace FixMyCampus.Application.Tests.Services;

public class SlaServiceTests
{
    [Fact]
    public async Task CreatePolicyAsync_ValidRequest_CreatesPolicy()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var service = new SlaService(context);
        var request = new CreateSlaPolicyRequest(
            Name: "Critical Response SLA",
            Priority: TicketPriority.Critical,
            ResponseTargetHours: 2,
            ResolutionTargetHours: 8,
            WarningThresholdPercentage: 75,
            CategoryId: null,
            CampusId: null);

        // Act
        var result = await service.CreatePolicyAsync(request);

        // Assert
        Assert.NotEqual(Guid.Empty, result.Id);
        Assert.Equal("Critical Response SLA", result.Name);
        Assert.Equal(TicketPriority.Critical, result.Priority);
        Assert.Equal(2, result.ResponseTargetHours);
        Assert.Equal(8, result.ResolutionTargetHours);
        Assert.True(result.IsActive);

        var saved = await context.SlaPolicies.FindAsync(result.Id);
        Assert.NotNull(saved);
        Assert.Equal(TicketPriority.Critical, saved.Priority);
    }

    [Fact]
    public async Task GetPolicyByIdAsync_ExistingId_ReturnsDto()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var policy = new SlaPolicy("High SLA", TicketPriority.High, 4, 16, 80);
        context.SlaPolicies.Add(policy);
        await context.SaveChangesAsync();

        var service = new SlaService(context);

        // Act
        var result = await service.GetPolicyByIdAsync(policy.Id);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(policy.Id, result.Id);
        Assert.Equal("High SLA", result.Name);
    }

    [Fact]
    public async Task GetPolicyByIdAsync_NonExistent_ThrowsKeyNotFoundException()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var service = new SlaService(context);

        // Act & Assert
        await Assert.ThrowsAsync<KeyNotFoundException>(() =>
            service.GetPolicyByIdAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task UpdatePolicyAsync_ModifiesTargets()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var policy = new SlaPolicy("Standard SLA", TicketPriority.Medium, 12, 48, 75);
        context.SlaPolicies.Add(policy);
        await context.SaveChangesAsync();

        var service = new SlaService(context);
        var update = new UpdateSlaPolicyRequest("Updated SLA", 6, 24, 70);

        // Act
        var result = await service.UpdatePolicyAsync(policy.Id, update);

        // Assert
        Assert.Equal("Updated SLA", result.Name);
        Assert.Equal(6, result.ResponseTargetHours);
        Assert.Equal(24, result.ResolutionTargetHours);
        Assert.Equal(70, result.WarningThresholdPercentage);
    }

    [Fact]
    public async Task DeletePolicyAsync_DeactivatesPolicy()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var policy = new SlaPolicy("Active SLA", TicketPriority.Low, 24, 96, 80);
        context.SlaPolicies.Add(policy);
        await context.SaveChangesAsync();

        var service = new SlaService(context);

        // Act
        await service.DeletePolicyAsync(policy.Id);

        // Assert
        var saved = await context.SlaPolicies.FindAsync(policy.Id);
        Assert.NotNull(saved);
        Assert.False(saved.IsActive);
    }

    [Fact]
    public async Task GetPoliciesAsync_ReturnsPaginatedList()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        context.SlaPolicies.AddRange(
            new SlaPolicy("P1", TicketPriority.Low, 10, 20, 80),
            new SlaPolicy("P2", TicketPriority.High, 2, 4, 80));
        await context.SaveChangesAsync();

        var service = new SlaService(context);

        // Act
        var result = await service.GetPoliciesAsync(page: 1, pageSize: 10);

        // Assert
        Assert.Equal(2, result.TotalCount);
        Assert.Equal(2, result.Items.Count);
    }
}
