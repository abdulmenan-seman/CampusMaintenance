using FixMyCampus.Domain.Entities;

namespace FixMyCampus.Domain.Tests.Entities;

public sealed class TechnicianProfileTests
{
    // ── Shared valid test data ──────────────────────────────────────────────
    private static readonly Guid ValidUserId = Guid.NewGuid();
    private static readonly Guid ValidSkillId = Guid.NewGuid();
    private static readonly Guid AnotherSkillId = Guid.NewGuid();

    private static TechnicianProfile CreateValid() =>
        new(ValidUserId, "EMP-001", "Senior electrical technician.");

    // ── 1. Construction ─────────────────────────────────────────────────────

    [Fact]
    public void Constructor_ValidUserId_CreatesActiveProfile()
    {
        var profile = new TechnicianProfile(ValidUserId);

        Assert.Equal(ValidUserId, profile.UserId);
        Assert.Null(profile.EmployeeIdentifier);
        Assert.Null(profile.Description);
        Assert.True(profile.IsActive);
        Assert.Empty(profile.Skills);
    }

    [Fact]
    public void Constructor_AllParams_SetsAllProperties()
    {
        var profile = new TechnicianProfile(ValidUserId, "EMP-001", "Electrical specialist.");

        Assert.Equal("EMP-001", profile.EmployeeIdentifier);
        Assert.Equal("Electrical specialist.", profile.Description);
    }

    [Fact]
    public void Constructor_AssignsNonEmptyId()
    {
        Assert.NotEqual(Guid.Empty, CreateValid().Id);
    }

    [Fact]
    public void Constructor_EmptyUserId_Throws()
    {
        Assert.Throws<ArgumentException>(() => new TechnicianProfile(Guid.Empty));
    }

    [Fact]
    public void Constructor_WhitespaceEmployeeIdentifier_NormalizesToNull()
    {
        var profile = new TechnicianProfile(ValidUserId, "   ");

        Assert.Null(profile.EmployeeIdentifier);
    }

    [Fact]
    public void Constructor_WhitespaceDescription_NormalizesToNull()
    {
        var profile = new TechnicianProfile(ValidUserId, null, "   ");

        Assert.Null(profile.Description);
    }

    [Fact]
    public void Constructor_EmployeeIdentifierWithWhitespace_Trimmed()
    {
        var profile = new TechnicianProfile(ValidUserId, "  EMP-002  ");

        Assert.Equal("EMP-002", profile.EmployeeIdentifier);
    }

    // ── 2. Audit timestamps ─────────────────────────────────────────────────

    [Fact]
    public void Constructor_CreatedAt_IsDefaultBeforePersistence()
    {
        Assert.Equal(default, CreateValid().CreatedAt);
    }

    [Fact]
    public void Constructor_UpdatedAt_IsNullBeforePersistence()
    {
        Assert.Null(CreateValid().UpdatedAt);
    }

    // ── 3. UpdateDetails ────────────────────────────────────────────────────

    [Fact]
    public void UpdateDetails_ValidInputs_UpdatesProperties()
    {
        var profile = CreateValid();

        profile.UpdateDetails("EMP-999", "HVAC specialist.");

        Assert.Equal("EMP-999", profile.EmployeeIdentifier);
        Assert.Equal("HVAC specialist.", profile.Description);
    }

    [Fact]
    public void UpdateDetails_NullInputs_ClearsBothFields()
    {
        var profile = CreateValid();

        profile.UpdateDetails(null, null);

        Assert.Null(profile.EmployeeIdentifier);
        Assert.Null(profile.Description);
    }

    // ── 4. Activate / Deactivate ────────────────────────────────────────────

    [Fact]
    public void Deactivate_ActiveProfile_SetsIsActiveFalse()
    {
        var profile = CreateValid();

        profile.Deactivate();

        Assert.False(profile.IsActive);
    }

    [Fact]
    public void Activate_InactiveProfile_SetsIsActiveTrue()
    {
        var profile = CreateValid();
        profile.Deactivate();

        profile.Activate();

        Assert.True(profile.IsActive);
    }

    // ── 5. AddSkill / RemoveSkill ───────────────────────────────────────────

    [Fact]
    public void AddSkill_ValidSkillId_AddsAssociation()
    {
        var profile = CreateValid();

        profile.AddSkill(ValidSkillId);

        Assert.Single(profile.Skills);
        Assert.Equal(ValidSkillId, profile.Skills.First().SkillId);
    }

    [Fact]
    public void AddSkill_SetsCorrectTechnicianProfileId()
    {
        var profile = CreateValid();

        profile.AddSkill(ValidSkillId);

        Assert.Equal(profile.Id, profile.Skills.First().TechnicianProfileId);
    }

    [Fact]
    public void AddSkill_DuplicateSkillId_IsIdempotent()
    {
        var profile = CreateValid();

        profile.AddSkill(ValidSkillId);
        profile.AddSkill(ValidSkillId);

        Assert.Single(profile.Skills);
    }

    [Fact]
    public void AddSkill_MultipleDistinctSkills_AddsAll()
    {
        var profile = CreateValid();

        profile.AddSkill(ValidSkillId);
        profile.AddSkill(AnotherSkillId);

        Assert.Equal(2, profile.Skills.Count);
    }

    [Fact]
    public void AddSkill_EmptyGuid_Throws()
    {
        var profile = CreateValid();

        Assert.Throws<ArgumentException>(() => profile.AddSkill(Guid.Empty));
    }

    [Fact]
    public void RemoveSkill_ExistingSkill_RemovesAssociation()
    {
        var profile = CreateValid();
        profile.AddSkill(ValidSkillId);

        profile.RemoveSkill(ValidSkillId);

        Assert.Empty(profile.Skills);
    }

    [Fact]
    public void RemoveSkill_NonExistentSkill_IsNoOp()
    {
        var profile = CreateValid();
        profile.AddSkill(ValidSkillId);

        profile.RemoveSkill(AnotherSkillId);

        Assert.Single(profile.Skills);
    }

    [Fact]
    public void RemoveSkill_RemovesOnlyTargetSkill()
    {
        var profile = CreateValid();
        profile.AddSkill(ValidSkillId);
        profile.AddSkill(AnotherSkillId);

        profile.RemoveSkill(ValidSkillId);

        Assert.Single(profile.Skills);
        Assert.Equal(AnotherSkillId, profile.Skills.First().SkillId);
    }
}

