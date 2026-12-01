using FixMyCampus.Application.DTOs.Technicians;
using FixMyCampus.Application.Tests.Common;
using FixMyCampus.Domain.Entities;
using FixMyCampus.Domain.Enums;
using FixMyCampus.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;

namespace FixMyCampus.Application.Tests.Services;

public class TechnicianServiceTests
{
    [Fact]
    public async Task CreateAsync_ValidRequest_CreatesTechnicianProfile()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var service = new TechnicianService(context);
        var userId = Guid.NewGuid();
        var request = new CreateTechnicianProfileRequest(userId, "TECH-001", "Master Plumber");

        // Act
        var result = await service.CreateAsync(request, CancellationToken.None);

        // Assert
        Assert.NotEqual(Guid.Empty, result.Id);
        Assert.Equal(userId, result.UserId);
        Assert.Equal("TECH-001", result.EmployeeIdentifier);
        Assert.Equal("Master Plumber", result.Description);
        Assert.True(result.IsActive);

        var saved = await context.TechnicianProfiles.FindAsync(result.Id);
        Assert.NotNull(saved);
        Assert.Equal(userId, saved.UserId);
    }

    [Fact]
    public async Task CreateAsync_DuplicateUserId_ThrowsInvalidOperationException()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var userId = Guid.NewGuid();
        context.TechnicianProfiles.Add(new TechnicianProfile(userId, "EMP-1"));
        await context.SaveChangesAsync();

        var service = new TechnicianService(context);
        var request = new CreateTechnicianProfileRequest(userId, "EMP-2", "Duplicate user");

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.CreateAsync(request, CancellationToken.None));
    }

    [Fact]
    public async Task CreateAsync_EmptyUserId_ThrowsArgumentException()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var service = new TechnicianService(context);
        var request = new CreateTechnicianProfileRequest(Guid.Empty, "EMP-1", "No user");

        // Act & Assert
        await Assert.ThrowsAsync<ArgumentException>(() =>
            service.CreateAsync(request, CancellationToken.None));
    }

    [Fact]
    public async Task GetByIdAsync_ExistingProfile_ReturnsDetailsWithAuthorizations()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var userId = Guid.NewGuid();
        var profile = new TechnicianProfile(userId, "EMP-10", "HVAC Lead");
        var campus = new Campus("North Campus", "NC", "UTC");
        var skill = new Skill("HVAC");

        context.TechnicianProfiles.Add(profile);
        context.Campuses.Add(campus);
        context.Skills.Add(skill);
        await context.SaveChangesAsync();

        profile.AddSkill(skill.Id);
        var grant = new TechnicianCampus(profile.Id, campus.Id, Guid.NewGuid(), DateTimeOffset.UtcNow);
        context.TechnicianCampuses.Add(grant);
        await context.SaveChangesAsync();

        var service = new TechnicianService(context);

        // Act
        var result = await service.GetByIdAsync(profile.Id, CancellationToken.None);

        // Assert
        Assert.Equal(profile.Id, result.Id);
        Assert.Single(result.SkillIds);
        Assert.Equal(skill.Id, result.SkillIds[0]);
        Assert.Single(result.CampusAuthorizations);
        Assert.Equal(campus.Id, result.CampusAuthorizations[0].CampusId);
        Assert.Equal(TechnicianAuthorizationStatus.Active, result.CampusAuthorizations[0].AuthorizationStatus);
    }

    [Fact]
    public async Task GetByIdAsync_NonExistent_ThrowsKeyNotFoundException()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var service = new TechnicianService(context);

        // Act & Assert
        await Assert.ThrowsAsync<KeyNotFoundException>(() =>
            service.GetByIdAsync(Guid.NewGuid(), CancellationToken.None));
    }

    [Fact]
    public async Task GetAllAsync_Paginated_ReturnsProfiles()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        context.TechnicianProfiles.AddRange(
            new TechnicianProfile(Guid.NewGuid(), "EMP-1"),
            new TechnicianProfile(Guid.NewGuid(), "EMP-2"));
        await context.SaveChangesAsync();

        var service = new TechnicianService(context);

        // Act
        var result = await service.GetAllAsync(1, 10, CancellationToken.None);

        // Assert
        Assert.Equal(2, result.TotalCount);
        Assert.Equal(2, result.Items.Count);
    }

    [Fact]
    public async Task UpdateAsync_ValidRequest_UpdatesDetails()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var profile = new TechnicianProfile(Guid.NewGuid(), "OLD-ID", "Old Desc");
        context.TechnicianProfiles.Add(profile);
        await context.SaveChangesAsync();

        var service = new TechnicianService(context);
        var request = new UpdateTechnicianProfileRequest("NEW-ID", "Updated Specialist");

        // Act
        var result = await service.UpdateAsync(profile.Id, request, CancellationToken.None);

        // Assert
        Assert.Equal("NEW-ID", result.EmployeeIdentifier);
        Assert.Equal("Updated Specialist", result.Description);
    }

    [Fact]
    public async Task AddSkillAsync_ValidSkill_AddsSkill()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var profile = new TechnicianProfile(Guid.NewGuid(), "EMP-1");
        var skill = new Skill("Carpentry");
        context.TechnicianProfiles.Add(profile);
        context.Skills.Add(skill);
        await context.SaveChangesAsync();

        var service = new TechnicianService(context);

        // Act
        await service.AddSkillAsync(profile.Id, skill.Id, CancellationToken.None);

        // Assert
        var updated = await context.TechnicianProfiles.Include(t => t.Skills).FirstAsync(t => t.Id == profile.Id);
        Assert.Single(updated.Skills);
        Assert.Equal(skill.Id, updated.Skills.First().SkillId);
    }

    [Fact]
    public async Task RemoveSkillAsync_ExistingSkill_RemovesSkill()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var profile = new TechnicianProfile(Guid.NewGuid(), "EMP-1");
        var skill = new Skill("Plumbing");
        context.TechnicianProfiles.Add(profile);
        context.Skills.Add(skill);
        await context.SaveChangesAsync();

        profile.AddSkill(skill.Id);
        await context.SaveChangesAsync();

        var service = new TechnicianService(context);

        // Act
        await service.RemoveSkillAsync(profile.Id, skill.Id, CancellationToken.None);

        // Assert
        var updated = await context.TechnicianProfiles.Include(t => t.Skills).FirstAsync(t => t.Id == profile.Id);
        Assert.Empty(updated.Skills);
    }

    [Fact]
    public async Task AuthorizeCampusAsync_NewCampus_CreatesActiveGrant()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var profile = new TechnicianProfile(Guid.NewGuid(), "EMP-1");
        var campus = new Campus("South Campus", "SC", "UTC");
        context.TechnicianProfiles.Add(profile);
        context.Campuses.Add(campus);
        await context.SaveChangesAsync();

        var service = new TechnicianService(context);
        var adminId = Guid.NewGuid().ToString();

        // Act
        await service.AuthorizeCampusAsync(profile.Id, new AuthorizeTechnicianCampusRequest(campus.Id, "Primary Campus"), adminId, CancellationToken.None);

        // Assert
        var grant = await context.TechnicianCampuses.FirstOrDefaultAsync(tc => tc.TechnicianProfileId == profile.Id && tc.CampusId == campus.Id);
        Assert.NotNull(grant);
        Assert.Equal(TechnicianAuthorizationStatus.Active, grant.AuthorizationStatus);
    }

    [Fact]
    public async Task AuthorizeCampusAsync_AlreadyActive_ThrowsInvalidOperationException()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var profile = new TechnicianProfile(Guid.NewGuid(), "EMP-1");
        var campus = new Campus("South Campus", "SC", "UTC");
        context.TechnicianProfiles.Add(profile);
        context.Campuses.Add(campus);
        await context.SaveChangesAsync();

        var grant = new TechnicianCampus(profile.Id, campus.Id, Guid.NewGuid(), DateTimeOffset.UtcNow);
        context.TechnicianCampuses.Add(grant);
        await context.SaveChangesAsync();

        var service = new TechnicianService(context);

        // Act & Assert (INV-4.9 Idempotency guard)
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.AuthorizeCampusAsync(profile.Id, new AuthorizeTechnicianCampusRequest(campus.Id, null), Guid.NewGuid().ToString(), CancellationToken.None));
    }

    [Fact]
    public async Task AuthorizeCampusAsync_PreviouslyRevoked_ReactivatesGrant()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var profile = new TechnicianProfile(Guid.NewGuid(), "EMP-1");
        var campus = new Campus("East Campus", "EC", "UTC");
        context.TechnicianProfiles.Add(profile);
        context.Campuses.Add(campus);
        await context.SaveChangesAsync();

        var grant = new TechnicianCampus(profile.Id, campus.Id, Guid.NewGuid(), DateTimeOffset.UtcNow);
        grant.Revoke(DateTimeOffset.UtcNow);
        context.TechnicianCampuses.Add(grant);
        await context.SaveChangesAsync();

        var service = new TechnicianService(context);

        // Act
        await service.AuthorizeCampusAsync(profile.Id, new AuthorizeTechnicianCampusRequest(campus.Id, "Reactivating"), Guid.NewGuid().ToString(), CancellationToken.None);

        // Assert
        var updated = await context.TechnicianCampuses.FirstAsync(tc => tc.Id == grant.Id);
        Assert.Equal(TechnicianAuthorizationStatus.Active, updated.AuthorizationStatus);
    }

    [Fact]
    public async Task RevokeCampusAsync_ActiveGrant_MarksRevoked()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var profile = new TechnicianProfile(Guid.NewGuid(), "EMP-1");
        var campus = new Campus("West Campus", "WC", "UTC");
        context.TechnicianProfiles.Add(profile);
        context.Campuses.Add(campus);
        await context.SaveChangesAsync();

        var grant = new TechnicianCampus(profile.Id, campus.Id, Guid.NewGuid(), DateTimeOffset.UtcNow);
        context.TechnicianCampuses.Add(grant);
        await context.SaveChangesAsync();

        var service = new TechnicianService(context);

        // Act
        await service.RevokeCampusAsync(profile.Id, campus.Id, Guid.NewGuid().ToString(), CancellationToken.None);

        // Assert
        var revoked = await context.TechnicianCampuses.FirstAsync(tc => tc.Id == grant.Id);
        Assert.Equal(TechnicianAuthorizationStatus.Revoked, revoked.AuthorizationStatus);
        Assert.NotNull(revoked.RevokedAtUtc);
    }

    [Fact]
    public async Task Activate_And_DeactivateAsync_TogglesIsActive()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var profile = new TechnicianProfile(Guid.NewGuid(), "EMP-1");
        context.TechnicianProfiles.Add(profile);
        await context.SaveChangesAsync();

        var service = new TechnicianService(context);

        // Act: Deactivate
        await service.DeactivateAsync(profile.Id, CancellationToken.None);
        var deactivated = await context.TechnicianProfiles.FindAsync(profile.Id);
        Assert.NotNull(deactivated);
        Assert.False(deactivated.IsActive);

        // Act: Activate
        await service.ActivateAsync(profile.Id, CancellationToken.None);
        var reactivated = await context.TechnicianProfiles.FindAsync(profile.Id);
        Assert.NotNull(reactivated);
        Assert.True(reactivated.IsActive);
    }
}
