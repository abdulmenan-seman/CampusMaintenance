using FixMyCampus.Domain.ValueObjects;

namespace FixMyCampus.Domain.Tests.ValueObjects;

public class GeoLocationTests
{
    // ── 1. Valid Creation & Boundaries ─────────────────────────────────────────

    [Theory]
    [InlineData(0.0, 0.0)]
    [InlineData(7.5500, 37.8500)]           // Hossana, Ethiopia
    [InlineData(9.0300, 38.7400)]           // Addis Ababa, Ethiopia
    [InlineData(90.0, 180.0)]               // Upper bounds
    [InlineData(-90.0, -180.0)]             // Lower bounds
    [InlineData(89.999999, -179.999999)]
    public void Constructor_WithValidCoordinates_SetsPropertiesCorrectly(double lat, double lon)
    {
        // Act
        var location = new GeoLocation(lat, lon);

        // Assert
        Assert.Equal(lat, location.Latitude);
        Assert.Equal(lon, location.Longitude);
    }

    // ── 2. Invalid Latitude ────────────────────────────────────────────────────

    [Theory]
    [InlineData(90.000001)]
    [InlineData(91.0)]
    [InlineData(-90.000001)]
    [InlineData(-100.0)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void Constructor_WithInvalidLatitude_ThrowsArgumentOutOfRangeException(double invalidLat)
    {
        // Act & Assert
        var ex = Assert.Throws<ArgumentOutOfRangeException>(() =>
            new GeoLocation(invalidLat, 0.0));

        Assert.Equal("latitude", ex.ParamName);
    }

    // ── 3. Invalid Longitude ───────────────────────────────────────────────────

    [Theory]
    [InlineData(180.000001)]
    [InlineData(181.0)]
    [InlineData(-180.000001)]
    [InlineData(-200.0)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void Constructor_WithInvalidLongitude_ThrowsArgumentOutOfRangeException(double invalidLon)
    {
        // Act & Assert
        var ex = Assert.Throws<ArgumentOutOfRangeException>(() =>
            new GeoLocation(0.0, invalidLon));

        Assert.Equal("longitude", ex.ParamName);
    }

    // ── 4. Value-Object Equality ───────────────────────────────────────────────

    [Fact]
    public void Equals_WithSameCoordinates_ReturnsTrueAndMatchingHashCode()
    {
        // Arrange
        var loc1 = new GeoLocation(7.5500, 37.8500);
        var loc2 = new GeoLocation(7.5500, 37.8500);

        // Assert
        Assert.Equal(loc1, loc2);
        Assert.True(loc1 == loc2);
        Assert.Equal(loc1.GetHashCode(), loc2.GetHashCode());
    }

    [Fact]
    public void Equals_WithDifferentCoordinates_ReturnsFalse()
    {
        // Arrange
        var loc1 = new GeoLocation(7.5500, 37.8500);
        var loc2 = new GeoLocation(9.0300, 38.7400);

        // Assert
        Assert.NotEqual(loc1, loc2);
        Assert.True(loc1 != loc2);
    }

    // ── 5. ToString Representation ─────────────────────────────────────────────

    [Fact]
    public void ToString_FormatsWithCoordinates()
    {
        // Arrange
        var location = new GeoLocation(7.55, 37.85);

        // Act
        var result = location.ToString();

        // Assert
        Assert.Contains("7.55", result);
        Assert.Contains("37.85", result);
    }
}

