using FixMyCampus.Domain.Entities;

namespace FixMyCampus.Domain.Tests.Entities;

public class CampusTests
{
    private const string ValidName = "Main Campus";
    private const string ValidCode = "MC-001";
    private const string ValidTimeZone = "Africa/Addis_Ababa";
    private const string ValidDescription = "Primary university campus";
    private const string ValidAddress = "Hossana, Ethiopia";

    // ── 1. Happy Path & Initialization ─────────────────────────────────────────

    [Fact]
    public void Constructor_WithValidArguments_InitializesCampusCorrectly()
    {
        // Act
        var campus = new Campus(
            name: "  Main Campus  ",
            code: "  mc-001  ",
            timeZoneId: "  Africa/Addis_Ababa  ",
            description: "  Primary university campus  ",
            address: "  Hossana, Ethiopia  ");

        // Assert
        Assert.NotEqual(Guid.Empty, campus.Id);
        Assert.Equal("Main Campus", campus.Name);
        Assert.Equal("MC-001", campus.Code); // Normalized to uppercase & trimmed
        Assert.Equal("Africa/Addis_Ababa", campus.TimeZoneId);
        Assert.Equal("Primary university campus", campus.Description);
        Assert.Equal("Hossana, Ethiopia", campus.Address);
        Assert.True(campus.IsActive);
    }

    // ── 2. Audit Timestamp Initial State ───────────────────────────────────────

    [Fact]
    public void Constructor_AuditTimestamps_ShouldBeDefaultAndNullBeforePersistence()
    {
        // Act
        var campus = new Campus(ValidName, ValidCode, ValidTimeZone);

        // Assert - Domain entity does not assign its own audit timestamps
        Assert.Equal(default, campus.CreatedAt);
        Assert.Null(campus.UpdatedAt);
    }

    // ── 3. Constructor Validation Rules ────────────────────────────────────────

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_WithInvalidName_ThrowsArgumentException(string? invalidName)
    {
        // Act & Assert
        var ex = Assert.Throws<ArgumentException>(() =>
            new Campus(invalidName!, ValidCode, ValidTimeZone));

        Assert.Equal("name", ex.ParamName);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_WithInvalidCode_ThrowsArgumentException(string? invalidCode)
    {
        // Act & Assert
        var ex = Assert.Throws<ArgumentException>(() =>
            new Campus(ValidName, invalidCode!, ValidTimeZone));

        Assert.Equal("code", ex.ParamName);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_WithInvalidTimeZoneId_ThrowsArgumentException(string? invalidTimeZoneId)
    {
        // Act & Assert
        var ex = Assert.Throws<ArgumentException>(() =>
            new Campus(ValidName, ValidCode, invalidTimeZoneId!));

        Assert.Equal("timeZoneId", ex.ParamName);
    }

    // ── 4. Optional Fields Normalization ───────────────────────────────────────

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_WithEmptyOrWhitespaceOptionalFields_NormalizesToNull(string? emptyValue)
    {
        // Act
        var campus = new Campus(
            ValidName,
            ValidCode,
            ValidTimeZone,
            description: emptyValue,
            address: emptyValue);

        // Assert
        Assert.Null(campus.Description);
        Assert.Null(campus.Address);
    }

    // ── 5. Update Details (Happy Path) ─────────────────────────────────────────

    [Fact]
    public void UpdateDetails_WithValidArguments_UpdatesPropertiesCorrectly()
    {
        // Arrange
        var campus = new Campus(ValidName, ValidCode, ValidTimeZone);

        // Act
        campus.UpdateDetails(
            name: "  Science & Technology Campus  ",
            code: "  stc-002  ",
            timeZoneId: "  UTC  ",
            description: "  New campus site  ",
            address: "  Addis Ababa, Ethiopia  ");

        // Assert
        Assert.Equal("Science & Technology Campus", campus.Name);
        Assert.Equal("STC-002", campus.Code); // Normalized
        Assert.Equal("UTC", campus.TimeZoneId);
        Assert.Equal("New campus site", campus.Description);
        Assert.Equal("Addis Ababa, Ethiopia", campus.Address);
    }

    [Fact]
    public void UpdateDetails_AuditTimestamps_AreNotModifiedByDomainEntity()
    {
        // Arrange
        var campus = new Campus(ValidName, ValidCode, ValidTimeZone);

        // Act
        campus.UpdateDetails("New Name", "NEW-01", "UTC", null, null);

        // Assert - Timestamps must remain untouched by Domain entity methods
        Assert.Equal(default, campus.CreatedAt);
        Assert.Null(campus.UpdatedAt);
    }

    // ── 6. Atomicity on Update Failures ────────────────────────────────────────

    [Fact]
    public void UpdateDetails_WithInvalidCode_DoesNotPartiallyModifyName_AtomicFailure()
    {
        // Arrange
        var campus = new Campus(ValidName, ValidCode, ValidTimeZone, ValidDescription, ValidAddress);

        // Act & Assert
        var ex = Assert.Throws<ArgumentException>(() =>
            campus.UpdateDetails(
                name: "Brand New Name That Should Not Persist",
                code: "   ", // Invalid
                timeZoneId: "UTC",
                description: "New Desc",
                address: "New Addr"));

        Assert.Equal("code", ex.ParamName);

        // Verify entity state is 100% unchanged
        Assert.Equal(ValidName, campus.Name);
        Assert.Equal(ValidCode, campus.Code);
        Assert.Equal(ValidTimeZone, campus.TimeZoneId);
        Assert.Equal(ValidDescription, campus.Description);
        Assert.Equal(ValidAddress, campus.Address);
    }

    [Fact]
    public void UpdateDetails_WithInvalidTimeZone_DoesNotPartiallyModifyAnyFields_AtomicFailure()
    {
        // Arrange
        var campus = new Campus(ValidName, ValidCode, ValidTimeZone, ValidDescription, ValidAddress);

        // Act & Assert
        var ex = Assert.Throws<ArgumentException>(() =>
            campus.UpdateDetails(
                name: "New Name",
                code: "NEW-099",
                timeZoneId: "", // Invalid
                description: "New Desc",
                address: "New Addr"));

        Assert.Equal("timeZoneId", ex.ParamName);

        // Verify entity state is 100% unchanged
        Assert.Equal(ValidName, campus.Name);
        Assert.Equal(ValidCode, campus.Code);
        Assert.Equal(ValidTimeZone, campus.TimeZoneId);
        Assert.Equal(ValidDescription, campus.Description);
        Assert.Equal(ValidAddress, campus.Address);
    }

    // ── 7. State Transitions (Activate / Deactivate) ───────────────────────────

    [Fact]
    public void Deactivate_SetsIsActiveToFalse_AndActivateRestoresIt()
    {
        // Arrange
        var campus = new Campus(ValidName, ValidCode, ValidTimeZone);
        Assert.True(campus.IsActive);

        // Act 1: Deactivate
        campus.Deactivate();

        // Assert 1
        Assert.False(campus.IsActive);

        // Act 2: Activate
        campus.Activate();

        // Assert 2
        Assert.True(campus.IsActive);
    }

    [Fact]
    public void UpdateDetails_OnDeactivatedCampus_UpdatesFieldsWhilePreservingDeactivatedState()
    {
        // Arrange
        var campus = new Campus(ValidName, ValidCode, ValidTimeZone);
        campus.Deactivate();
        Assert.False(campus.IsActive);

        // Act
        campus.UpdateDetails("Updated Name", "UPD-001", "UTC", "Updated Desc", null);

        // Assert
        Assert.Equal("Updated Name", campus.Name);
        Assert.Equal("UPD-001", campus.Code);
        Assert.False(campus.IsActive); // Remains deactivated
    }
}

