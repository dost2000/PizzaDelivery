namespace PizzaDelivery.Core.Domain;

/// <summary>A point on the map (WGS 84 degrees). Decimal, like every number in Core.</summary>
public sealed record GeoPoint(decimal Latitude, decimal Longitude)
{
    private const double EarthRadiusKm = 6371.0;

    public decimal Latitude { get; } = Latitude is >= -90m and <= 90m
        ? Latitude
        : throw new ArgumentOutOfRangeException(nameof(Latitude), Latitude, "Ендік −90…90 аралығында болуы тиіс.");

    public decimal Longitude { get; } = Longitude is >= -180m and <= 180m
        ? Longitude
        : throw new ArgumentOutOfRangeException(nameof(Longitude), Longitude, "Бойлық −180…180 аралығында болуы тиіс.");

    /// <summary>Straight-line (great-circle) distance in kilometres, rounded to 0.01 km.</summary>
    public decimal DistanceKmTo(GeoPoint other)
    {
        ArgumentNullException.ThrowIfNull(other);

        // Haversine formula. Trigonometry needs double; only the rounded result leaves this method.
        var lat1 = ToRadians(Latitude);
        var lat2 = ToRadians(other.Latitude);
        var dLat = lat2 - lat1;
        var dLon = ToRadians(other.Longitude) - ToRadians(Longitude);

        var a = Math.Pow(Math.Sin(dLat / 2), 2) + Math.Cos(lat1) * Math.Cos(lat2) * Math.Pow(Math.Sin(dLon / 2), 2);
        var km = 2 * EarthRadiusKm * Math.Asin(Math.Min(1.0, Math.Sqrt(a)));
        return Math.Round((decimal)km, 2, MidpointRounding.AwayFromZero);
    }

    private static double ToRadians(decimal degrees) => (double)degrees * Math.PI / 180.0;
}
