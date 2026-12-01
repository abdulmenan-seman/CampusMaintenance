using FixMyCampus.Domain.Entities;

namespace FixMyCampus.Domain.Tests.Entities;

public sealed class SkillTests
{
    // ── Shared valid test data ──────────────────────────────────────────────
    private const string ValidName = "Electrical Repair";
    private const string ValidDescription = "Handles electrical faults and wiring.";

    // ── 1. Construction ─────────────────────────────────────────────────────

    [Fact]
    public void Constructor_ValidName_CreatesActiveSkill()
    {
        var skill = new Skill(ValidName);

        Assert.Equal(ValidName, skill.Name);
        Assert.Null(skill.Description);
        Assert.True(skill.IsActive);
    }

    [Fact]
    public void Constructor_ValidNameAndDescription_SetsAllProperties()
    {
        var skill = new Skill(ValidName, ValidDescription);

        Assert.Equal(ValidName, skill.Name);
        Assert.Equal(ValidDescription, skill.Description);
        Assert.True(skill.IsActive);
    }

    [Fact]
    public void Constructor_AssignsNonEmptyId()
    {
        var skill = new Skill(ValidName);

        Assert.NotEqual(Guid.Empty, skill.Id);
    }

    [Fact]
    public void Constructor_NameWithSurroundingWhitespace_TrimsName()
    {
        var skill = new Skill("  Plumbing  ");

        Assert.Equal("Plumbing", skill.Name);
    }

    [Fact]
    public void Constructor_DescriptionWithSurroundingWhitespace_TrimsDescription()
    {
        var skill = new Skill(ValidName, "  Fixes pipes.  ");

        Assert.Equal("Fixes pipes.", skill.Description);
    }

    [Fact]
    public void Constructor_WhitespaceDescription_NormalizesToNull()
    {
        var skill = new Skill(ValidName, "   ");

        Assert.Null(skill.Description);
    }

    [Fact]
    public void Constructor_NullDescription_LeavesDescriptionNull()
    {
        var skill = new Skill(ValidName, null);

        Assert.Null(skill.Description);
    }

    // ── 2. Audit timestamps ─────────────────────────────────────────────────

    [Fact]
    public void Constructor_CreatedAt_IsDefaultBeforePersistence()
    {
        var skill = new Skill(ValidName);

        // Domain entity does not set timestamps; persistence layer does.
        Assert.Equal(default, skill.CreatedAt);
    }

    [Fact]
    public void Constructor_UpdatedAt_IsNullBeforePersistence()
    {
        var skill = new Skill(ValidName);

        Assert.Null(skill.UpdatedAt);
    }

    // ── 3. Name validation ──────────────────────────────────────────────────

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_InvalidName_ThrowsArgumentException(string? invalidName)
    {
        Assert.Throws<ArgumentException>(() => new Skill(invalidName!));
    }

    // ── 4. UpdateDetails ────────────────────────────────────────────────────

    [Fact]
    public void UpdateDetails_ValidInputs_UpdatesAllProperties()
    {
        var skill = new Skill(ValidName, ValidDescription);

        skill.UpdateDetails("HVAC Maintenance", "Handles heating and cooling systems.");

        Assert.Equal("HVAC Maintenance", skill.Name);
        Assert.Equal("Handles heating and cooling systems.", skill.Description);
    }

    [Fact]
    public void UpdateDetails_ClearsDescription_WhenNullProvided()
    {
        var skill = new Skill(ValidName, ValidDescription);

        skill.UpdateDetails("HVAC Maintenance", null);

        Assert.Null(skill.Description);
    }

    [Fact]
    public void UpdateDetails_ClearsDescription_WhenWhitespaceProvided()
    {
        var skill = new Skill(ValidName, ValidDescription);

        skill.UpdateDetails("HVAC Maintenance", "   ");

        Assert.Null(skill.Description);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void UpdateDetails_InvalidName_ThrowsAndLeavesEntityUnchanged(string? invalidName)
    {
        var skill = new Skill(ValidName, ValidDescription);

        Assert.Throws<ArgumentException>(() => skill.UpdateDetails(invalidName!, "New description"));

        // Entity must be fully unchanged after a failed update
        Assert.Equal(ValidName, skill.Name);
        Assert.Equal(ValidDescription, skill.Description);
    }

    [Fact]
    public void UpdateDetails_NameWithWhitespace_TrimsName()
    {
        var skill = new Skill(ValidName);

        skill.UpdateDetails("  Carpentry  ", null);

        Assert.Equal("Carpentry", skill.Name);
    }

    // ── 5. Activate / Deactivate ────────────────────────────────────────────

    [Fact]
    public void Deactivate_ActiveSkill_SetsIsActiveFalse()
    {
        var skill = new Skill(ValidName);

        skill.Deactivate();

        Assert.False(skill.IsActive);
    }

    [Fact]
    public void Activate_InactiveSkill_SetsIsActiveTrue()
    {
        var skill = new Skill(ValidName);
        skill.Deactivate();

        skill.Activate();

        Assert.True(skill.IsActive);
    }

    [Fact]
    public void Deactivate_DoesNotChangeNameOrDescription()
    {
        var skill = new Skill(ValidName, ValidDescription);

        skill.Deactivate();

        Assert.Equal(ValidName, skill.Name);
        Assert.Equal(ValidDescription, skill.Description);
    }

    [Fact]
    public void Activate_IsIdempotent_WhenAlreadyActive()
    {
        var skill = new Skill(ValidName);

        skill.Activate();

        Assert.True(skill.IsActive);
    }

    [Fact]
    public void Deactivate_IsIdempotent_WhenAlreadyInactive()
    {
        var skill = new Skill(ValidName);
        skill.Deactivate();

        skill.Deactivate();

        Assert.False(skill.IsActive);
    }
}

