namespace FixMyCampus.Domain.ValueObjects;

/// <summary>
/// Immutable value object representing a geographic location in WGS 84 coordinates.
/// </summary>
public sealed record GeoLocation
{
    public double Latitude { get; }
    public double Longitude { get; }

    public GeoLocation(double latitude, double longitude)
    {
        if (!double.IsFinite(latitude) || latitude is < -90.0 or > 90.0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(latitude),
                latitude,
                "Latitude must be a finite number between -90.0 and +90.0 degrees.");
        }

        if (!double.IsFinite(longitude) || longitude is < -180.0 or > 180.0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(longitude),
                longitude,
                "Longitude must be a finite number between -180.0 and +180.0 degrees.");
        }

        Latitude = latitude;
        Longitude = longitude;
    }

    public override string ToString() => $"{Latitude:F6}, {Longitude:F6}";
}

