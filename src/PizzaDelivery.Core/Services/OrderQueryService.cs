using PizzaDelivery.Core.Domain;
using PizzaDelivery.Core.Repositories;

namespace PizzaDelivery.Core.Services;

/// <summary>Read-only order queries. Dates are calendar days in <paramref name="timeZone"/> (default: local).</summary>
public sealed class OrderQueryService(IOrderRepository orders, TimeZoneInfo? timeZone = null)
{
    private static readonly OrderStatus[] ActiveStatuses = [OrderStatus.New, OrderStatus.Preparing, OrderStatus.OnTheWay];

    private readonly IOrderRepository _orders = orders ?? throw new ArgumentNullException(nameof(orders));
    private readonly TimeZoneInfo _timeZone = timeZone ?? TimeZoneInfo.Local;

    public Order? FindByNumber(string number) =>
        _orders.GetAll()
            .FirstOrDefault(o => string.Equals(o.Number, number?.Trim(), StringComparison.OrdinalIgnoreCase));

    public IReadOnlyList<Order> FindByDate(DateOnly date) => FindByDateRange(date, date);

    /// <summary>Both ends are inclusive.</summary>
    public IReadOnlyList<Order> FindByDateRange(DateOnly from, DateOnly to)
    {
        OrderDates.EnsureValidRange(from, to);

        return _orders.GetAll()
            .Select(o => (Order: o, Date: o.LocalDate(_timeZone)))
            .Where(x => x.Date >= from && x.Date <= to)
            .Select(x => x.Order)
            .OrderBy(o => o.CreatedAt)
            .ToList()
            .AsReadOnly();
    }

    /// <summary>The work queue: New, Preparing, OnTheWay — oldest first.</summary>
    public IReadOnlyList<Order> GetActive() =>
        _orders.GetAll()
            .Where(o => ActiveStatuses.Contains(o.Status))
            .OrderBy(o => o.CreatedAt)
            .ThenBy(o => o.Number, StringComparer.Ordinal)
            .ToList()
            .AsReadOnly();

    public IReadOnlyList<Order> FilterByStatus(OrderStatus status) =>
        _orders.GetAll()
            .Where(o => o.Status == status)
            .OrderBy(o => o.CreatedAt)
            .ToList()
            .AsReadOnly();
}
