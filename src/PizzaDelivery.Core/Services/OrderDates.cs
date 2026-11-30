using PizzaDelivery.Core.Domain;

namespace PizzaDelivery.Core.Services;

internal static class OrderDates
{
    /// <summary>Calendar date of CreatedAt in the given time zone (the operator's local day).</summary>
    public static DateOnly LocalDate(this Order order, TimeZoneInfo timeZone) =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(order.CreatedAt, timeZone).DateTime);

    public static void EnsureValidRange(DateOnly? from, DateOnly? to)
    {
        if (from > to)
        {
            throw new ArgumentException("Бастапқы күн соңғы күннен кейін болмауы тиіс.", nameof(from));
        }
    }
}
