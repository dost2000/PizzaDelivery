using PizzaDelivery.Core.Discounts;
using PizzaDelivery.Core.Domain;

namespace PizzaDelivery.Tests;

internal static class TestOrders
{
    public const decimal ZoneFee = 800m;

    public static ZoneSnapshot Zone(decimal fee = ZoneFee, decimal? freeFrom = null) =>
        new("center", "Орталық", fee, freeFrom);

    public static Order Create(ZoneSnapshot? zone = null, string number = "P-20261130-0001", DateTimeOffset? createdAt = null) =>
        new(number, createdAt ?? DateTimeOffset.UtcNow, "Айгерім", "+77001234567", "Абай даңғылы, 1", zone ?? Zone());

    /// <summary>Adds a Medium pizza line with the given unit price (uses the internal OrderLine constructor).</summary>
    public static OrderLine AddLine(this Order order, decimal unitPrice, int quantity = 1, params ExtraSnapshot[] extras)
    {
        var line = new OrderLine(Guid.NewGuid(), "margherita", "Маргарита", PizzaSize.Medium, unitPrice, extras, quantity);
        order.AddLine(line);
        return line;
    }
}

/// <summary>Fixed clock; local time zone is UTC so dates do not depend on the test machine.</summary>
internal sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => now;

    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
}

/// <summary>Creates a unique temp folder and deletes it afterwards.</summary>
internal sealed class TempDirectory : IDisposable
{
    public string Path { get; } =
        System.IO.Path.Combine(System.IO.Path.GetTempPath(), "PizzaDeliveryTests", Guid.NewGuid().ToString("N"));

    public string File(string name) => System.IO.Path.Combine(Path, name);

    public void Dispose()
    {
        if (Directory.Exists(Path))
        {
            Directory.Delete(Path, recursive: true);
        }
    }
}

/// <summary>Always applicable rule with a fixed raw discount, for edge cases.</summary>
internal sealed class FixedDiscountRule(string code, decimal amount) : IDiscountRule
{
    public string Code { get; } = code;

    public bool IsApplicable(Order order, decimal subtotal) => true;

    public decimal Calculate(decimal subtotal) => amount;
}
