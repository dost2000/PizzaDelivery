using System.Globalization;

namespace PizzaDelivery.Core.Exceptions;

/// <summary>The address is farther from every branch than couriers go.</summary>
public sealed class DeliveryOutOfRangeException(decimal distanceKm, decimal maxDistanceKm)
    : DomainException(
        $"Мекенжай жеткізу аймағынан тыс: ең жақын филиалға дейін {Km(distanceKm)} км (ең көбі {Km(maxDistanceKm)} км).")
{
    private static readonly NumberFormatInfo Format = new() { NumberDecimalSeparator = "," };

    public decimal DistanceKm { get; } = distanceKm;
    public decimal MaxDistanceKm { get; } = maxDistanceKm;

    private static string Km(decimal value) => value.ToString("0.#", Format);
}
