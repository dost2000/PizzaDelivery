using PizzaDelivery.Core.Domain;
using PizzaDelivery.Core.Exceptions;
using PizzaDelivery.Core.Repositories;

namespace PizzaDelivery.Core.Services;

/// <summary>Delivery prices and timing. All rules in one place, so they are easy to explain and to test.</summary>
public sealed record DeliveryTariff
{
    public static DeliveryTariff Default { get; } = new();

    /// <summary>Fixed part of the fee.</summary>
    public decimal BaseFee { get; init; } = 500m;

    public decimal FeePerKm { get; init; } = 150m;

    /// <summary>The fee is rounded up to a multiple of this amount (no "1 237 ₸").</summary>
    public decimal FeeStep { get; init; } = 50m;

    /// <summary>Subtotal from which delivery is free; null — never free.</summary>
    public decimal? FreeDeliveryFrom { get; init; } = 10_000m;

    /// <summary>Couriers do not go farther than this (road distance).</summary>
    public decimal MaxDistanceKm { get; init; } = 15m;

    /// <summary>Roads are longer than a straight line; road distance ≈ straight distance × this factor.</summary>
    public decimal RoadFactor { get; init; } = 1.3m;

    public int KitchenMinutes { get; init; } = 20;

    public decimal CourierSpeedKmh { get; init; } = 25m;

    /// <summary>BaseFee + FeePerKm × km, rounded up to FeeStep.</summary>
    public decimal CalculateFee(decimal distanceKm) =>
        Math.Ceiling((BaseFee + FeePerKm * distanceKm) / FeeStep) * FeeStep;

    /// <summary>Kitchen time + courier time, rounded up to 5 minutes.</summary>
    public int CalculateMinutes(decimal distanceKm)
    {
        var total = KitchenMinutes + distanceKm / CourierSpeedKmh * 60m;
        return (int)(Math.Ceiling(total / 5m) * 5m);
    }
}

/// <summary>Delivery offer from one branch to one point.</summary>
public sealed record DeliveryQuote(
    Branch Branch, GeoPoint Destination, decimal DistanceKm, decimal Fee, decimal? FreeDeliveryThreshold,
    int EstimatedMinutes, bool IsWithinRange)
{
    /// <summary>Terms copied into the order (snapshot): later tariff or branch changes do not affect it.</summary>
    public ZoneSnapshot ToSnapshot() => new(
        Branch.Id,
        Branch.Name,
        Fee,
        FreeDeliveryThreshold,
        new DeliveryRoute(Branch.Address, Branch.Location, Destination, DistanceKm, EstimatedMinutes));
}

/// <summary>Chooses the branch that delivers an order and prices the delivery by distance.</summary>
public sealed class DeliveryService(IMenuRepository menu, DeliveryTariff? tariff = null)
{
    private readonly IMenuRepository _menu = menu ?? throw new ArgumentNullException(nameof(menu));

    public DeliveryTariff Tariff { get; } = tariff ?? DeliveryTariff.Default;

    /// <summary>Offers from every branch, nearest first (branches out of range are marked, not removed).</summary>
    public IReadOnlyList<DeliveryQuote> QuoteAll(GeoPoint destination)
    {
        ArgumentNullException.ThrowIfNull(destination);
        return _menu.GetBranches()
            .Select(branch => CreateQuote(branch, destination))
            .OrderBy(q => q.DistanceKm)
            .ToList()
            .AsReadOnly();
    }

    /// <summary>
    /// Offer from the nearest branch.
    /// Throws <see cref="DeliveryOutOfRangeException"/> when even the nearest one is too far.
    /// </summary>
    public DeliveryQuote Quote(GeoPoint destination)
    {
        var nearest = QuoteAll(destination).FirstOrDefault()
                      ?? throw new InvalidOperationException("Мәзірде бірде-бір филиал жоқ, жеткізу мүмкін емес.");
        return nearest.IsWithinRange
            ? nearest
            : throw new DeliveryOutOfRangeException(nearest.DistanceKm, Tariff.MaxDistanceKm);
    }

    private DeliveryQuote CreateQuote(Branch branch, GeoPoint destination)
    {
        var roadKm = Math.Round(branch.Location.DistanceKmTo(destination) * Tariff.RoadFactor, 1, MidpointRounding.AwayFromZero);
        return new DeliveryQuote(
            branch,
            destination,
            roadKm,
            Tariff.CalculateFee(roadKm),
            Tariff.FreeDeliveryFrom,
            Tariff.CalculateMinutes(roadKm),
            roadKm <= Tariff.MaxDistanceKm);
    }
}
