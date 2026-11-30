using PizzaDelivery.Core.Domain;
using PizzaDelivery.Core.Repositories;

namespace PizzaDelivery.Core.Services;

/// <param name="TotalAmount">Sum of line totals (before order-level discount and delivery).</param>
public sealed record PopularItemReport(string ItemName, int TotalQuantity, decimal TotalAmount);

public sealed record RevenueReport(DateOnly? From, DateOnly? To, int OrderCount, decimal TotalRevenue, decimal AverageCheck);

public sealed record StatusCountReport(OrderStatus Status, int Count);

public sealed class ReportService(IOrderRepository orders, PricingService pricing, TimeZoneInfo? timeZone = null)
{
    private readonly IOrderRepository _orders = orders ?? throw new ArgumentNullException(nameof(orders));
    private readonly PricingService _pricing = pricing ?? throw new ArgumentNullException(nameof(pricing));
    private readonly TimeZoneInfo _timeZone = timeZone ?? TimeZoneInfo.Local;

    /// <summary>
    /// Best sellers among non-cancelled orders, grouped by the name snapshot
    /// (all sizes together). Sorted by quantity, then amount, both descending.
    /// </summary>
    public IReadOnlyList<PopularItemReport> GetPopularItems(int top = 5)
    {
        if (top <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(top), top, "Саны 0-ден үлкен болуы тиіс.");
        }

        return _orders.GetAll()
            .Where(o => o.Status != OrderStatus.Cancelled)
            .SelectMany(o => o.Lines)
            .GroupBy(l => l.ItemNameSnapshot)
            .Select(g => new PopularItemReport(g.Key, g.Sum(l => l.Quantity), g.Sum(l => l.LineTotal)))
            .OrderByDescending(r => r.TotalQuantity)
            .ThenByDescending(r => r.TotalAmount)
            .ThenBy(r => r.ItemName, StringComparer.Ordinal)
            .Take(top)
            .ToList()
            .AsReadOnly();
    }

    /// <summary>
    /// Revenue of Delivered orders whose CreatedAt day is in [from, to] (null = open end).
    /// Total of each order comes from PricingService; the average check is rounded to whole tenge.
    /// </summary>
    public RevenueReport GetDeliveredRevenue(DateOnly? from = null, DateOnly? to = null)
    {
        OrderDates.EnsureValidRange(from, to);

        var totals = _orders.GetAll()
            .Where(o => o.Status == OrderStatus.Delivered)
            .Select(o => (Order: o, Date: o.LocalDate(_timeZone)))
            .Where(x => (from is null || x.Date >= from) && (to is null || x.Date <= to))
            .Select(x => _pricing.Calculate(x.Order).Total)
            .ToList();

        var revenue = totals.Sum();
        var average = totals.Count == 0
            ? 0m
            : Math.Round(revenue / totals.Count, 0, MidpointRounding.AwayFromZero);

        return new RevenueReport(from, to, totals.Count, revenue, average);
    }

    /// <summary>Order count for every status (statuses with no orders included as 0), in enum order.</summary>
    public IReadOnlyList<StatusCountReport> GetStatusSummary()
    {
        var counts = _orders.GetAll()
            .GroupBy(o => o.Status)
            .ToDictionary(g => g.Key, g => g.Count());

        return Enum.GetValues<OrderStatus>()
            .Select(s => new StatusCountReport(s, counts.GetValueOrDefault(s)))
            .ToList()
            .AsReadOnly();
    }
}
