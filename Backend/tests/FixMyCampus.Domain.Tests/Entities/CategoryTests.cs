using FixMyCampus.Domain.Entities;
using FixMyCampus.Domain.Enums;

namespace FixMyCampus.Domain.Tests.Entities;

public sealed class CategoryTests
{
    // ── Shared valid test data ──────────────────────────────────────────────
    private const string ValidName = "Electrical";
    private const string ValidDescription = "Electrical maintenance and repairs.";
    private static readonly TicketPriority ValidPriority = TicketPriority.High;
    private static readonly Guid ValidSkillId = Guid.NewGuid();
    private static readonly Guid AnotherSkillId = Guid.NewGuid();

    // ── 1. Construction ─────────────────────────────────────────────────────

    [Fact]
    public void Constructor_ValidName_CreatesActiveCategory()
    {
        var category = new Category(ValidName);

        Assert.Equal(ValidName, category.Name);
        Assert.Null(category.Description);
        Assert.Null(category.DefaultPriority);
        Assert.True(category.IsActive);
        Assert.Empty(category.RequiredSkills);
    }

    [Fact]
    public void Constructor_AllOptionalParams_SetsAllProperties()
    {
        var category = new Category(ValidName, ValidDescription, ValidPriority);

        Assert.Equal(ValidName, category.Name);
        Assert.Equal(ValidDescription, category.Description);
        Assert.Equal(ValidPriority, category.DefaultPriority);
    }

    [Fact]
    public void Constructor_AssignsNonEmptyId()
    {
        var category = new Category(ValidName);

        Assert.NotEqual(Guid.Empty, category.Id);
    }

    [Fact]
    public void Constructor_NameWithSurroundingWhitespace_TrimsName()
    {
        var category = new Category("  Plumbing  ");

        Assert.Equal("Plumbing", category.Name);
    }

    [Fact]
    public void Constructor_DescriptionWithSurroundingWhitespace_TrimsDescription()
    {
        var category = new Category(ValidName, "  Handles pipes.  ");

        Assert.Equal("Handles pipes.", category.Description);
    }

    [Fact]
    public void Constructor_WhitespaceDescription_NormalizesToNull()
    {
        var category = new Category(ValidName, "   ");

        Assert.Null(category.Description);
    }

    // ── 2. Audit timestamps ─────────────────────────────────────────────────

    [Fact]
    public void Constructor_CreatedAt_IsDefaultBeforePersistence()
    {
        var category = new Category(ValidName);

        Assert.Equal(default, category.CreatedAt);
    }

    [Fact]
    public void Constructor_UpdatedAt_IsNullBeforePersistence()
    {
        var category = new Category(ValidName);

        Assert.Null(category.UpdatedAt);
    }

    // ── 3. Name validation ──────────────────────────────────────────────────

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_InvalidName_ThrowsArgumentException(string? invalidName)
    {
        Assert.Throws<ArgumentException>(() => new Category(invalidName!));
    }

    // ── 4. DefaultPriority validation ───────────────────────────────────────

    [Fact]
    public void Constructor_InvalidPriorityValue_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() => new Category(ValidName, null, (TicketPriority)99));
    }

    [Theory]
    [InlineData(TicketPriority.Low)]
    [InlineData(TicketPriority.Medium)]
    [InlineData(TicketPriority.High)]
    [InlineData(TicketPriority.Critical)]
    public void Constructor_AllValidPriorities_AreAccepted(TicketPriority priority)
    {
        var category = new Category(ValidName, null, priority);

        Assert.Equal(priority, category.DefaultPriority);
    }

    // ── 5. UpdateDetails ────────────────────────────────────────────────────

    [Fact]
    public void UpdateDetails_ValidInputs_UpdatesAllProperties()
    {
        var category = new Category(ValidName, ValidDescription, ValidPriority);

        category.UpdateDetails("HVAC", "Heating and cooling.", TicketPriority.Medium);

        Assert.Equal("HVAC", category.Name);
        Assert.Equal("Heating and cooling.", category.Description);
        Assert.Equal(TicketPriority.Medium, category.DefaultPriority);
    }

    [Fact]
    public void UpdateDetails_ClearsDescription_WhenNullProvided()
    {
        var category = new Category(ValidName, ValidDescription, ValidPriority);

        category.UpdateDetails("HVAC", null, null);

        Assert.Null(category.Description);
        Assert.Null(category.DefaultPriority);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void UpdateDetails_InvalidName_ThrowsAndLeavesEntityUnchanged(string? invalidName)
    {
        var category = new Category(ValidName, ValidDescription, ValidPriority);

        Assert.Throws<ArgumentException>(() =>
            category.UpdateDetails(invalidName!, "New description", TicketPriority.Low));

        // Entity must be fully unchanged after a failed update
        Assert.Equal(ValidName, category.Name);
        Assert.Equal(ValidDescription, category.Description);
        Assert.Equal(ValidPriority, category.DefaultPriority);
    }

    [Fact]
    public void UpdateDetails_InvalidPriority_ThrowsAndLeavesEntityUnchanged()
    {
        var category = new Category(ValidName, ValidDescription, ValidPriority);

        Assert.Throws<ArgumentException>(() =>
            category.UpdateDetails("HVAC", "New description", (TicketPriority)99));

        // Entity must be fully unchanged after a failed update
        Assert.Equal(ValidName, category.Name);
        Assert.Equal(ValidDescription, category.Description);
        Assert.Equal(ValidPriority, category.DefaultPriority);
    }

    // ── 6. AddRequiredSkill ─────────────────────────────────────────────────

    [Fact]
    public void AddRequiredSkill_ValidSkillId_AddsAssociation()
    {
        var category = new Category(ValidName);

        category.AddRequiredSkill(ValidSkillId);

        Assert.Single(category.RequiredSkills);
        Assert.Equal(ValidSkillId, category.RequiredSkills.First().SkillId);
    }

    [Fact]
    public void AddRequiredSkill_SetsCorrectCategoryId()
    {
        var category = new Category(ValidName);

        category.AddRequiredSkill(ValidSkillId);

        Assert.Equal(category.Id, category.RequiredSkills.First().CategoryId);
    }

    [Fact]
    public void AddRequiredSkill_DuplicateSkillId_IsIdempotent()
    {
        var category = new Category(ValidName);

        category.AddRequiredSkill(ValidSkillId);
        category.AddRequiredSkill(ValidSkillId);

        Assert.Single(category.RequiredSkills);
    }

    [Fact]
    public void AddRequiredSkill_MultipleDistinctSkills_AddsAll()
    {
        var category = new Category(ValidName);

        category.AddRequiredSkill(ValidSkillId);
        category.AddRequiredSkill(AnotherSkillId);

        Assert.Equal(2, category.RequiredSkills.Count);
    }

    [Fact]
    public void AddRequiredSkill_EmptyGuid_ThrowsArgumentException()
    {
        var category = new Category(ValidName);

        Assert.Throws<ArgumentException>(() => category.AddRequiredSkill(Guid.Empty));
    }

    // ── 7. RemoveRequiredSkill ──────────────────────────────────────────────

    [Fact]
    public void RemoveRequiredSkill_ExistingSkill_RemovesAssociation()
    {
        var category = new Category(ValidName);
        category.AddRequiredSkill(ValidSkillId);

        category.RemoveRequiredSkill(ValidSkillId);

        Assert.Empty(category.RequiredSkills);
    }

    [Fact]
    public void RemoveRequiredSkill_NonExistentSkill_IsNoOp()
    {
        var category = new Category(ValidName);
        category.AddRequiredSkill(ValidSkillId);

        category.RemoveRequiredSkill(AnotherSkillId);

        Assert.Single(category.RequiredSkills);
    }

    [Fact]
    public void RemoveRequiredSkill_RemovesOnlyTargetSkill()
    {
        var category = new Category(ValidName);
        category.AddRequiredSkill(ValidSkillId);
        category.AddRequiredSkill(AnotherSkillId);

        category.RemoveRequiredSkill(ValidSkillId);

        Assert.Single(category.RequiredSkills);
        Assert.Equal(AnotherSkillId, category.RequiredSkills.First().SkillId);
    }

    // ── 8. Activate / Deactivate ────────────────────────────────────────────

    [Fact]
    public void Deactivate_ActiveCategory_SetsIsActiveFalse()
    {
        var category = new Category(ValidName);

        category.Deactivate();

        Assert.False(category.IsActive);
    }

    [Fact]
    public void Activate_InactiveCategory_SetsIsActiveTrue()
    {
        var category = new Category(ValidName);
        category.Deactivate();

        category.Activate();

        Assert.True(category.IsActive);
    }

    [Fact]
    public void Deactivate_DoesNotChangeNameDescriptionOrPriority()
    {
        var category = new Category(ValidName, ValidDescription, ValidPriority);

        category.Deactivate();

        Assert.Equal(ValidName, category.Name);
        Assert.Equal(ValidDescription, category.Description);
        Assert.Equal(ValidPriority, category.DefaultPriority);
    }

    [Fact]
    public void Activate_IsIdempotent_WhenAlreadyActive()
    {
        var category = new Category(ValidName);

        category.Activate();

        Assert.True(category.IsActive);
    }

    [Fact]
    public void Deactivate_IsIdempotent_WhenAlreadyInactive()
    {
        var category = new Category(ValidName);
        category.Deactivate();

        category.Deactivate();

        Assert.False(category.IsActive);
    }
}

