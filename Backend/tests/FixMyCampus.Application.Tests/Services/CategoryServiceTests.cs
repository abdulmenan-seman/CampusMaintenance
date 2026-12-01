using FixMyCampus.Application.DTOs.Categories;
using FixMyCampus.Application.Tests.Common;
using FixMyCampus.Domain.Entities;
using FixMyCampus.Domain.Enums;
using FixMyCampus.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;

namespace FixMyCampus.Application.Tests.Services;

public class CategoryServiceTests
{
    [Fact]
    public async Task CreateAsync_ValidRequest_CreatesCategory()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var service = new CategoryService(context);
        var request = new CreateCategoryRequest("Plumbing", "Water and drain issues", TicketPriority.High);

        // Act
        var result = await service.CreateAsync(request, CancellationToken.None);

        // Assert
        Assert.NotEqual(Guid.Empty, result.Id);
        Assert.Equal("Plumbing", result.Name);
        Assert.Equal("Water and drain issues", result.Description);
        Assert.Equal(TicketPriority.High, result.DefaultPriority);
        Assert.True(result.IsActive);

        var saved = await context.Categories.FindAsync(result.Id);
        Assert.NotNull(saved);
        Assert.Equal("Plumbing", saved.Name);
    }

    [Fact]
    public async Task GetByIdAsync_ExistingCategory_ReturnsDetailsWithSkills()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var category = new Category("Electrical", "Wiring and power", TicketPriority.Critical);
        var skill = new Skill("Electrician", "Certified electrician");
        context.Categories.Add(category);
        context.Skills.Add(skill);
        await context.SaveChangesAsync();

        category.AddRequiredSkill(skill.Id);
        await context.SaveChangesAsync();

        var service = new CategoryService(context);

        // Act
        var result = await service.GetByIdAsync(category.Id, CancellationToken.None);

        // Assert
        Assert.Equal(category.Id, result.Id);
        Assert.Equal("Electrical", result.Name);
        Assert.Single(result.RequiredSkillIds);
        Assert.Contains(skill.Id, result.RequiredSkillIds);
    }

    [Fact]
    public async Task GetByIdAsync_NonExistentCategory_ThrowsKeyNotFoundException()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var service = new CategoryService(context);

        // Act & Assert
        await Assert.ThrowsAsync<KeyNotFoundException>(() => service.GetByIdAsync(Guid.NewGuid(), CancellationToken.None));
    }

    [Fact]
    public async Task GetAllAsync_ReturnsActiveCategories()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var cat1 = new Category("Cat 1", null, null);
        var cat2 = new Category("Cat 2", null, null);
        var inactive = new Category("Cat 3", null, null);
        inactive.Deactivate();

        context.Categories.AddRange(cat1, cat2, inactive);
        await context.SaveChangesAsync();

        var service = new CategoryService(context);

        // Act
        var result = await service.GetAllAsync(1, 10, CancellationToken.None);

        // Assert
        Assert.Equal(2, result.TotalCount);
        Assert.Equal(2, result.Items.Count);
        Assert.DoesNotContain(result.Items, c => c.Name == "Cat 3");
    }

    [Fact]
    public async Task AddRequiredSkillAsync_ValidSkill_AddsSkillToCategory()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var category = new Category("HVAC", "Heating and Cooling", TicketPriority.High);
        var skill = new Skill("HVAC Tech", "Certified HVAC");
        context.Categories.Add(category);
        context.Skills.Add(skill);
        await context.SaveChangesAsync();

        var service = new CategoryService(context);

        // Act
        await service.AddRequiredSkillAsync(category.Id, skill.Id, CancellationToken.None);

        // Assert
        var savedCategory = await context.Categories.Include(c => c.RequiredSkills).FirstOrDefaultAsync(c => c.Id == category.Id);
        Assert.NotNull(savedCategory);
        Assert.Single(savedCategory.RequiredSkills);
        Assert.Equal(skill.Id, savedCategory.RequiredSkills.First().SkillId);
    }

    [Fact]
    public async Task AddRequiredSkillAsync_NonExistentSkill_ThrowsKeyNotFoundException()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var category = new Category("HVAC", null, null);
        context.Categories.Add(category);
        await context.SaveChangesAsync();

        var service = new CategoryService(context);

        // Act & Assert
        await Assert.ThrowsAsync<KeyNotFoundException>(() => service.AddRequiredSkillAsync(category.Id, Guid.NewGuid(), CancellationToken.None));
    }

    [Fact]
    public async Task RemoveRequiredSkillAsync_RemovesSkillFromCategory()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var category = new Category("HVAC", "Heating and Cooling", TicketPriority.High);
        var skill = new Skill("HVAC Tech", "Certified HVAC");
        context.Categories.Add(category);
        context.Skills.Add(skill);
        await context.SaveChangesAsync();

        category.AddRequiredSkill(skill.Id);
        await context.SaveChangesAsync();

        var service = new CategoryService(context);

        // Act
        await service.RemoveRequiredSkillAsync(category.Id, skill.Id, CancellationToken.None);

        // Assert
        var savedCategory = await context.Categories.Include(c => c.RequiredSkills).FirstOrDefaultAsync(c => c.Id == category.Id);
        Assert.NotNull(savedCategory);
        Assert.Empty(savedCategory.RequiredSkills);
    }

    [Fact]
    public async Task DeactivateAsync_And_ActivateAsync_TogglesStatus()
    {
        // Arrange
        using var context = TestDbContextFactory.Create();
        var category = new Category("Carpentry", null, null);
        context.Categories.Add(category);
        await context.SaveChangesAsync();

        var service = new CategoryService(context);

        // Deactivate
        await service.DeactivateAsync(category.Id, CancellationToken.None);
        var deactivated = await context.Categories.FindAsync(category.Id);
        Assert.NotNull(deactivated);
        Assert.False(deactivated.IsActive);

        // Activate
        await service.ActivateAsync(category.Id, CancellationToken.None);
        var activated = await context.Categories.FindAsync(category.Id);
        Assert.NotNull(activated);
        Assert.True(activated.IsActive);
    }
}

