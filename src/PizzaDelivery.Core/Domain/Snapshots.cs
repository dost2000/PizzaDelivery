namespace PizzaDelivery.Core.Domain;

/// <summary>Extra data copied at the moment it was added to an order line.</summary>
public sealed record ExtraSnapshot(string ExtraId, string Name, decimal Price)
{
    public string ExtraId { get; } = Guard.NotBlank(ExtraId, nameof(ExtraId));
    public string Name { get; } = Guard.NotBlank(Name, nameof(Name));
    public decimal Price { get; } = Guard.NonNegativePrice(Price, nameof(Price));

    public static ExtraSnapshot From(Extra extra)
    {
        ArgumentNullException.ThrowIfNull(extra);
        return new ExtraSnapshot(extra.Id, extra.Name, extra.Price);
    }
}

/// <summary>
/// Delivery terms copied when the order was created: which branch delivers, the fee and, for orders
/// delivered from a branch, the route. (The name is kept from the earlier zone-based delivery so that
/// saved orders still load.)
/// </summary>
/// <param name="ZoneId">Id of the delivering branch.</param>
/// <param name="Name">Name of the delivering branch.</param>
/// <param name="Route">Where from and where to; null only for orders saved before branches existed.</param>
public sealed record ZoneSnapshot(
    string ZoneId, string Name, decimal Fee, decimal? FreeDeliveryThreshold, DeliveryRoute? Route = null)
{
    public string ZoneId { get; } = Guard.NotBlank(ZoneId, nameof(ZoneId));
    public string Name { get; } = Guard.NotBlank(Name, nameof(Name));
    public decimal Fee { get; } = Guard.NonNegativePrice(Fee, nameof(Fee));

    public decimal? FreeDeliveryThreshold { get; } = FreeDeliveryThreshold is { } threshold
        ? Guard.NonNegativePrice(threshold, nameof(FreeDeliveryThreshold))
        : null;

    public decimal GetFee(decimal subtotal) =>
        FreeDeliveryThreshold is { } threshold && subtotal >= threshold ? 0m : Fee;
}

/// <summary>Delivery route copied into the order: from the branch to the customer.</summary>
/// <param name="DistanceKm">Estimated road distance.</param>
/// <param name="EstimatedMinutes">Cooking + courier time promised to the customer.</param>
public sealed record DeliveryRoute(
    string BranchAddress, GeoPoint From, GeoPoint To, decimal DistanceKm, int EstimatedMinutes)
{
    public string BranchAddress { get; } = Guard.NotBlank(BranchAddress, nameof(BranchAddress));
    public GeoPoint From { get; } = From ?? throw new ArgumentNullException(nameof(From));
    public GeoPoint To { get; } = To ?? throw new ArgumentNullException(nameof(To));
    public decimal DistanceKm { get; } = Guard.NonNegativeAmount(DistanceKm, nameof(DistanceKm));
    public int EstimatedMinutes { get; } = Guard.Positive(EstimatedMinutes, nameof(EstimatedMinutes));
}

/// <summary>One entry per status the order entered, including the initial New.</summary>
public sealed record StatusHistoryEntry(OrderStatus Status, DateTimeOffset ChangedAt, string? Reason);
