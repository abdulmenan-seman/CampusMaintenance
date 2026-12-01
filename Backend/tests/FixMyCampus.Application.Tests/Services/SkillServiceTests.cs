using FixMyCampus.Application.DTOs.Skills;
using FixMyCampus.Application.Tests.Common;
using FixMyCampus.Domain.Entities;
using FixMyCampus.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;

namespace FixMyCampus.Application.Tests.Services;

public class SkillServiceTests
{
    [Fact]
    public async Task CreateAsync_ValidRequest_CreatesSkill()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var service = new SkillService(context);
        var request = new CreateSkillRequest("Plumbing", "Pipe repair and drain clearing");

        // Act
        var result = await service.CreateAsync(request, CancellationToken.None);

        // Assert
        Assert.NotEqual(Guid.Empty, result.Id);
        Assert.Equal("Plumbing", result.Name);
        Assert.Equal("Pipe repair and drain clearing", result.Description);
        Assert.True(result.IsActive);

        var saved = await context.Skills.FindAsync(result.Id);
        Assert.NotNull(saved);
        Assert.Equal("Plumbing", saved.Name);
    }

    [Fact]
    public async Task CreateAsync_DuplicateName_ThrowsInvalidOperationException()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        context.Skills.Add(new Skill("Electrical", "High voltage"));
        await context.SaveChangesAsync();

        var service = new SkillService(context);
        var request = new CreateSkillRequest("electrical", "Wiring");

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.CreateAsync(request, CancellationToken.None));
    }

    [Fact]
    public async Task CreateAsync_EmptyName_ThrowsArgumentException()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var service = new SkillService(context);
        var request = new CreateSkillRequest("   ", "Description");

        // Act & Assert
        await Assert.ThrowsAsync<ArgumentException>(() =>
            service.CreateAsync(request, CancellationToken.None));
    }

    [Fact]
    public async Task GetByIdAsync_ExistingSkill_ReturnsDetails()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var skill = new Skill("HVAC", "Heating and air conditioning");
        context.Skills.Add(skill);
        await context.SaveChangesAsync();

        var service = new SkillService(context);

        // Act
        var result = await service.GetByIdAsync(skill.Id, CancellationToken.None);

        // Assert
        Assert.Equal(skill.Id, result.Id);
        Assert.Equal("HVAC", result.Name);
        Assert.Equal("Heating and air conditioning", result.Description);
        Assert.True(result.IsActive);
    }

    [Fact]
    public async Task GetByIdAsync_NonExistent_ThrowsKeyNotFoundException()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var service = new SkillService(context);

        // Act & Assert
        await Assert.ThrowsAsync<KeyNotFoundException>(() =>
            service.GetByIdAsync(Guid.NewGuid(), CancellationToken.None));
    }

    [Fact]
    public async Task GetAllAsync_Paginated_ReturnsAlphabeticalList()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        context.Skills.AddRange(
            new Skill("Plumbing"),
            new Skill("Carpentry"),
            new Skill("Electrical"));
        await context.SaveChangesAsync();

        var service = new SkillService(context);

        // Act
        var result = await service.GetAllAsync(1, 10, CancellationToken.None);

        // Assert
        Assert.Equal(3, result.TotalCount);
        Assert.Equal("Carpentry", result.Items[0].Name);
        Assert.Equal("Electrical", result.Items[1].Name);
        Assert.Equal("Plumbing", result.Items[2].Name);
    }

    [Fact]
    public async Task UpdateAsync_ValidRequest_UpdatesSkill()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var skill = new Skill("Carpentry", "Wood work");
        context.Skills.Add(skill);
        await context.SaveChangesAsync();

        var service = new SkillService(context);
        var request = new UpdateSkillRequest("Fine Carpentry", "Cabinetry and doors");

        // Act
        var result = await service.UpdateAsync(skill.Id, request, CancellationToken.None);

        // Assert
        Assert.Equal("Fine Carpentry", result.Name);
        Assert.Equal("Cabinetry and doors", result.Description);

        var updated = await context.Skills.FindAsync(skill.Id);
        Assert.NotNull(updated);
        Assert.Equal("Fine Carpentry", updated.Name);
    }

    [Fact]
    public async Task UpdateAsync_DuplicateName_ThrowsInvalidOperationException()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        context.Skills.AddRange(
            new Skill("Plumbing"),
            new Skill("HVAC"));
        await context.SaveChangesAsync();

        var hvac = await context.Skills.FirstAsync(s => s.Name == "HVAC");
        var service = new SkillService(context);
        var request = new UpdateSkillRequest("Plumbing", "Colliding name");

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.UpdateAsync(hvac.Id, request, CancellationToken.None));
    }

    [Fact]
    public async Task Activate_And_DeactivateAsync_TogglesIsActive()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var skill = new Skill("Network", "Ethernet wiring");
        context.Skills.Add(skill);
        await context.SaveChangesAsync();

        var service = new SkillService(context);

        // Act: Deactivate
        await service.DeactivateAsync(skill.Id, CancellationToken.None);
        var deactivated = await context.Skills.FindAsync(skill.Id);
        Assert.NotNull(deactivated);
        Assert.False(deactivated.IsActive);

        // Act: Activate
        await service.ActivateAsync(skill.Id, CancellationToken.None);
        var reactivated = await context.Skills.FindAsync(skill.Id);
        Assert.NotNull(reactivated);
        Assert.True(reactivated.IsActive);
    }
}
