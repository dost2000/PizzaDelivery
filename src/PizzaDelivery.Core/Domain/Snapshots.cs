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

/// <summary>Delivery zone data copied when the order was created.</summary>
public sealed record ZoneSnapshot(string ZoneId, string Name, decimal Fee, decimal? FreeDeliveryThreshold)
{
    public string ZoneId { get; } = Guard.NotBlank(ZoneId, nameof(ZoneId));
    public string Name { get; } = Guard.NotBlank(Name, nameof(Name));
    public decimal Fee { get; } = Guard.NonNegativePrice(Fee, nameof(Fee));

    public decimal? FreeDeliveryThreshold { get; } = FreeDeliveryThreshold is { } threshold
        ? Guard.NonNegativePrice(threshold, nameof(FreeDeliveryThreshold))
        : null;

    public static ZoneSnapshot From(DeliveryZone zone)
    {
        ArgumentNullException.ThrowIfNull(zone);
        return new ZoneSnapshot(zone.Id, zone.Name, zone.Fee, zone.FreeDeliveryThreshold);
    }

    public decimal GetFee(decimal subtotal) =>
        FreeDeliveryThreshold is { } threshold && subtotal >= threshold ? 0m : Fee;
}

/// <summary>One entry per status the order entered, including the initial New.</summary>
public sealed record StatusHistoryEntry(OrderStatus Status, DateTimeOffset ChangedAt, string? Reason);
