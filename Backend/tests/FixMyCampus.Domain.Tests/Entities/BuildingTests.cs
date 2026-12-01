using FixMyCampus.Domain.Entities;
using FixMyCampus.Domain.ValueObjects;

namespace FixMyCampus.Domain.Tests.Entities;

public class BuildingTests
{
    private static readonly Guid ValidCampusId = Guid.NewGuid();
    private const string ValidName = "Engineering Hall";
    private const string ValidCode = "ENG-01";
    private const string ValidDescription = "College of Engineering Main Building";
    private const string ValidLocation = "North Quad, near Library";
    private static readonly GeoLocation ValidCoordinates = new(7.5501, 37.8502);

    // ── 1. Happy Path & Initialization ─────────────────────────────────────────

    [Fact]
    public void Constructor_WithValidArguments_InitializesBuildingCorrectly()
    {
        // Act
        var building = new Building(
            campusId: ValidCampusId,
            name: "  Engineering Hall  ",
            code: "  eng-01  ",
            description: "  College of Engineering Main Building  ",
            location: "  North Quad, near Library  ",
            coordinates: ValidCoordinates);

        // Assert
        Assert.NotEqual(Guid.Empty, building.Id);
        Assert.Equal(ValidCampusId, building.CampusId);
        Assert.Equal("Engineering Hall", building.Name);
        Assert.Equal("ENG-01", building.Code); // Normalized to uppercase & trimmed
        Assert.Equal("College of Engineering Main Building", building.Description);
        Assert.Equal("North Quad, near Library", building.Location);
        Assert.Equal(ValidCoordinates, building.Coordinates);
        Assert.True(building.IsActive);
    }

    [Fact]
    public void Constructor_WithoutOptionalParameters_InitializesWithDefaults()
    {
        // Act
        var building = new Building(ValidCampusId, ValidName, ValidCode);

        // Assert
        Assert.NotEqual(Guid.Empty, building.Id);
        Assert.Equal(ValidCampusId, building.CampusId);
        Assert.Equal(ValidName, building.Name);
        Assert.Equal(ValidCode, building.Code);
        Assert.Null(building.Description);
        Assert.Null(building.Location);
        Assert.Null(building.Coordinates);
        Assert.True(building.IsActive);
    }

    // ── 2. Audit Timestamp Initial State ───────────────────────────────────────

    [Fact]
    public void Constructor_AuditTimestamps_ShouldBeDefaultAndNullBeforePersistence()
    {
        // Act
        var building = new Building(ValidCampusId, ValidName, ValidCode);

        // Assert - Domain entity does not assign its own audit timestamps
        Assert.Equal(default, building.CreatedAt);
        Assert.Null(building.UpdatedAt);
    }

    // ── 3. Constructor Validation Rules ────────────────────────────────────────

    [Fact]
    public void Constructor_WithEmptyCampusId_ThrowsArgumentException()
    {
        // Act & Assert
        var ex = Assert.Throws<ArgumentException>(() =>
            new Building(Guid.Empty, ValidName, ValidCode));

        Assert.Equal("campusId", ex.ParamName);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_WithInvalidName_ThrowsArgumentException(string? invalidName)
    {
        // Act & Assert
        var ex = Assert.Throws<ArgumentException>(() =>
            new Building(ValidCampusId, invalidName!, ValidCode));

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
            new Building(ValidCampusId, ValidName, invalidCode!));

        Assert.Equal("code", ex.ParamName);
    }

    // ── 4. Optional Fields Normalization ───────────────────────────────────────

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_WithEmptyOrWhitespaceOptionalFields_NormalizesToNull(string? emptyValue)
    {
        // Act
        var building = new Building(
            ValidCampusId,
            ValidName,
            ValidCode,
            description: emptyValue,
            location: emptyValue,
            coordinates: null);

        // Assert
        Assert.Null(building.Description);
        Assert.Null(building.Location);
        Assert.Null(building.Coordinates);
    }

    // ── 5. Update Details (Happy Path) ─────────────────────────────────────────

    [Fact]
    public void UpdateDetails_WithValidArguments_UpdatesPropertiesCorrectly()
    {
        // Arrange
        var building = new Building(ValidCampusId, ValidName, ValidCode);
        var newCoordinates = new GeoLocation(9.0301, 38.7402);

        // Act
        building.UpdateDetails(
            name: "  Science Complex  ",
            code: "  sci-02  ",
            description: "  Laboratories and Classrooms  ",
            location: "  South Wing  ",
            coordinates: newCoordinates);

        // Assert
        Assert.Equal("Science Complex", building.Name);
        Assert.Equal("SCI-02", building.Code); // Normalized
        Assert.Equal("Laboratories and Classrooms", building.Description);
        Assert.Equal("South Wing", building.Location);
        Assert.Equal(newCoordinates, building.Coordinates);
    }

    [Fact]
    public void UpdateDetails_CanReplaceAndRemoveCoordinates()
    {
        // Arrange
        var initialCoordinates = new GeoLocation(7.5501, 37.8502);
        var building = new Building(
            ValidCampusId,
            ValidName,
            ValidCode,
            coordinates: initialCoordinates);

        Assert.Equal(initialCoordinates, building.Coordinates);

        // Act 1: Replace coordinates with new location
        var updatedCoordinates = new GeoLocation(7.5520, 37.8530);
        building.UpdateDetails(ValidName, ValidCode, null, null, updatedCoordinates);

        // Assert 1: Replaced
        Assert.Equal(updatedCoordinates, building.Coordinates);

        // Act 2: Remove coordinates by passing null
        building.UpdateDetails(ValidName, ValidCode, null, null, coordinates: null);

        // Assert 2: Removed
        Assert.Null(building.Coordinates);
    }

    [Fact]
    public void UpdateDetails_AuditTimestamps_AreNotModifiedByDomainEntity()
    {
        // Arrange
        var building = new Building(ValidCampusId, ValidName, ValidCode);

        // Act
        building.UpdateDetails("Updated Name", "UPD-01", null, null, null);

        // Assert - Timestamps must remain untouched by Domain entity methods
        Assert.Equal(default, building.CreatedAt);
        Assert.Null(building.UpdatedAt);
    }

    // ── 6. Atomicity on Update Failures ────────────────────────────────────────

    [Fact]
    public void UpdateDetails_WithInvalidName_DoesNotPartiallyModifyAnyFields_AtomicFailure()
    {
        // Arrange
        var building = new Building(
            ValidCampusId,
            ValidName,
            ValidCode,
            ValidDescription,
            ValidLocation,
            ValidCoordinates);

        var newCoordinates = new GeoLocation(9.0301, 38.7402);

        // Act & Assert
        var ex = Assert.Throws<ArgumentException>(() =>
            building.UpdateDetails(
                name: "   ", // Invalid
                code: "NEW-CODE",
                description: "New Description",
                location: "New Location",
                coordinates: newCoordinates));

        Assert.Equal("name", ex.ParamName);

        // Verify entity state is 100% unchanged
        Assert.Equal(ValidName, building.Name);
        Assert.Equal(ValidCode, building.Code);
        Assert.Equal(ValidDescription, building.Description);
        Assert.Equal(ValidLocation, building.Location);
        Assert.Equal(ValidCoordinates, building.Coordinates);
    }

    [Fact]
    public void UpdateDetails_WithInvalidCode_DoesNotPartiallyModifyNameOrOtherFields_AtomicFailure()
    {
        // Arrange
        var building = new Building(
            ValidCampusId,
            ValidName,
            ValidCode,
            ValidDescription,
            ValidLocation,
            ValidCoordinates);

        var newCoordinates = new GeoLocation(9.0301, 38.7402);

        // Act & Assert
        var ex = Assert.Throws<ArgumentException>(() =>
            building.UpdateDetails(
                name: "Brand New Name That Should Not Persist",
                code: "", // Invalid
                description: "New Description",
                location: "New Location",
                coordinates: newCoordinates));

        Assert.Equal("code", ex.ParamName);

        // Verify entity state is 100% unchanged
        Assert.Equal(ValidName, building.Name);
        Assert.Equal(ValidCode, building.Code);
        Assert.Equal(ValidDescription, building.Description);
        Assert.Equal(ValidLocation, building.Location);
        Assert.Equal(ValidCoordinates, building.Coordinates);
    }

    // ── 7. State Transitions (Activate / Deactivate) ───────────────────────────

    [Fact]
    public void Deactivate_SetsIsActiveToFalse_AndActivateRestoresIt()
    {
        // Arrange
        var building = new Building(ValidCampusId, ValidName, ValidCode);
        Assert.True(building.IsActive);

        // Act 1: Deactivate
        building.Deactivate();

        // Assert 1
        Assert.False(building.IsActive);

        // Act 2: Activate
        building.Activate();

        // Assert 2
        Assert.True(building.IsActive);
    }

    [Fact]
    public void UpdateDetails_OnDeactivatedBuilding_UpdatesFieldsWhilePreservingDeactivatedState()
    {
        // Arrange
        var building = new Building(ValidCampusId, ValidName, ValidCode);
        building.Deactivate();
        Assert.False(building.IsActive);

        // Act
        building.UpdateDetails("Updated Name", "UPD-001", "Updated Desc", null, null);

        // Assert
        Assert.Equal("Updated Name", building.Name);
        Assert.Equal("UPD-001", building.Code);
        Assert.False(building.IsActive); // Remains deactivated
    }
}

