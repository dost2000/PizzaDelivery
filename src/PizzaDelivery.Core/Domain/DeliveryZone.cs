namespace PizzaDelivery.Core.Domain;

public sealed class DeliveryZone
{
    /// <param name="freeDeliveryThreshold">Subtotal from which delivery is free; null means never free.</param>
    public DeliveryZone(string id, string name, decimal fee, decimal? freeDeliveryThreshold, int estimatedMinutes)
    {
        Id = Guard.NotBlank(id, nameof(id));
        Name = Guard.NotBlank(name, nameof(name));
        Fee = Guard.NonNegativePrice(fee, nameof(fee));
        FreeDeliveryThreshold = freeDeliveryThreshold is { } threshold
            ? Guard.NonNegativePrice(threshold, nameof(freeDeliveryThreshold))
            : null;
        EstimatedMinutes = Guard.Positive(estimatedMinutes, nameof(estimatedMinutes));
    }

    public string Id { get; }
    public string Name { get; }
    public decimal Fee { get; }
    public decimal? FreeDeliveryThreshold { get; }
    public int EstimatedMinutes { get; }

    /// <summary>Delivery fee for the given order subtotal.</summary>
    public decimal GetFee(decimal subtotal) =>
        FreeDeliveryThreshold is { } threshold && subtotal >= threshold ? 0m : Fee;
}
