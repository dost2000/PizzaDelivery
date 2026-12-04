using PizzaDelivery.Core.Discounts;
using PizzaDelivery.Core.Domain;
using PizzaDelivery.Core.Repositories;
using PizzaDelivery.Core.Services;

namespace PizzaDelivery.Tests;

/// <summary>Fluent builder: lines, discount and the target status are applied through the real services.</summary>
internal sealed class OrderBuilder
{
    private readonly List<(string Name, PizzaSize Size, decimal Price, int Quantity)> _lines = [];
    private string _number = "P-20261130-0001";
    private DateTimeOffset _createdAt = new(2026, 11, 30, 12, 0, 0, TimeSpan.Zero);
    private ZoneSnapshot _zone = new("center", "Орталық", 800m, 7000m);
    private OrderStatus _status = OrderStatus.New;
    private string? _discountCode;

    public OrderBuilder WithNumber(string number) { _number = number; return this; }

    public OrderBuilder CreatedAt(DateTimeOffset createdAt) { _createdAt = createdAt; return this; }

    public OrderBuilder WithZone(decimal fee, decimal? freeFrom) { _zone = new("zone", "Аймақ", fee, freeFrom); return this; }

    public OrderBuilder WithLine(string name, decimal price, int quantity = 1, PizzaSize size = PizzaSize.Medium)
    {
        _lines.Add((name, size, price, quantity));
        return this;
    }

    public OrderBuilder WithDiscount(string code) { _discountCode = code; return this; }

    public OrderBuilder InStatus(OrderStatus status) { _status = status; return this; }

    public Order Build()
    {
        var order = new Order(_number, _createdAt, "Клиент", "+77000000000", "Мекенжай", _zone);

        foreach (var (name, size, price, quantity) in _lines)
        {
            order.AddLine(new OrderLine(Guid.NewGuid(), name.ToLowerInvariant(), name, size, price, [], quantity));
        }

        if (_discountCode is not null)
        {
            new DiscountService(DiscountRuleCatalog.CreateDefault()).ApplyCode(order, _discountCode);
        }

        var statusService = new OrderStatusService(new FixedTimeProvider(_createdAt.AddMinutes(30)));
        foreach (var status in PathTo(_status))
        {
            statusService.ChangeStatus(order, status);
        }

        return order;
    }

    private static OrderStatus[] PathTo(OrderStatus target) => target switch
    {
        OrderStatus.New => [],
        OrderStatus.Preparing => [OrderStatus.Preparing],
        OrderStatus.OnTheWay => [OrderStatus.Preparing, OrderStatus.OnTheWay],
        OrderStatus.Delivered => [OrderStatus.Preparing, OrderStatus.OnTheWay, OrderStatus.Delivered],
        OrderStatus.Cancelled => [OrderStatus.Cancelled],
        _ => throw new ArgumentOutOfRangeException(nameof(target)),
    };
}

internal static class TestData
{
    private static DateTimeOffset Utc(int day, int hour, int minute = 0) => new(2026, 11, day, hour, minute, 0, TimeSpan.Zero);

    /// <summary>
    /// Six orders, added out of time order on purpose (zone: fee 800, free from 7000):
    /// <code>
    /// Number           Created      Status     Lines                          Total
    /// P-20261128-0001  28.11 10:00  Delivered  Маргарита×2 (2900), Пепперони   9200 (free delivery)
    /// P-20261129-0001  29.11 12:00  Delivered  Пепперони×2 (3400) + PIZZA10    6800-680+800 = 6920
    /// P-20261130-0001  30.11 09:00  Preparing  Маргарита×1
    /// P-20261130-0002  30.11 09:30  New        Төрт ірімшік×1 (3800)
    /// P-20261130-0003  30.11 10:00  OnTheWay   Маргарита×3
    /// P-20261130-0004  30.11 11:00  Cancelled  Пепперони×5  (must not count in "popular")
    /// </code>
    /// </summary>
    public static InMemoryOrderRepository SampleOrders()
    {
        var repo = new InMemoryOrderRepository();

        repo.Add(new OrderBuilder().WithNumber("P-20261130-0003").CreatedAt(Utc(30, 10))
            .WithLine("Маргарита", 2900m, 3).InStatus(OrderStatus.OnTheWay).Build());
        repo.Add(new OrderBuilder().WithNumber("P-20261128-0001").CreatedAt(Utc(28, 10))
            .WithLine("Маргарита", 2900m, 2).WithLine("Пепперони", 3400m).InStatus(OrderStatus.Delivered).Build());
        repo.Add(new OrderBuilder().WithNumber("P-20261130-0004").CreatedAt(Utc(30, 11))
            .WithLine("Пепперони", 3400m, 5).InStatus(OrderStatus.Cancelled).Build());
        repo.Add(new OrderBuilder().WithNumber("P-20261130-0001").CreatedAt(Utc(30, 9))
            .WithLine("Маргарита", 2900m).InStatus(OrderStatus.Preparing).Build());
        repo.Add(new OrderBuilder().WithNumber("P-20261129-0001").CreatedAt(Utc(29, 12))
            .WithLine("Пепперони", 3400m, 2).WithDiscount("PIZZA10").InStatus(OrderStatus.Delivered).Build());
        repo.Add(new OrderBuilder().WithNumber("P-20261130-0002").CreatedAt(Utc(30, 9, 30))
            .WithLine("Төрт ірімшік", 3800m).Build());

        return repo;
    }
}

internal sealed class InMemoryOrderRepository : IOrderRepository
{
    private readonly List<Order> _orders = [];

    public IReadOnlyList<Order> GetAll() => _orders.ToList().AsReadOnly();

    public Order? GetByNumber(string number) =>
        _orders.Find(o => string.Equals(o.Number, number, StringComparison.OrdinalIgnoreCase));

    public void Add(Order order)
    {
        if (GetByNumber(order.Number) is not null)
        {
            throw new InvalidOperationException($"{order.Number} бар.");
        }

        _orders.Add(order);
    }

    public void Update(Order order)
    {
        var index = _orders.FindIndex(o => o.Number == order.Number);
        if (index < 0)
        {
            throw new InvalidOperationException($"{order.Number} жоқ.");
        }

        _orders[index] = order;
    }
}

internal sealed class InMemoryMenuRepository : IMenuRepository
{
    public List<MenuItem> Items { get; } = [];
    public List<Extra> Extras { get; } = [];
    public List<Branch> Branches { get; } = [];

    public IReadOnlyList<MenuItem> GetMenuItems() => Items.AsReadOnly();
    public IReadOnlyList<Extra> GetExtras() => Extras.AsReadOnly();
    public IReadOnlyList<Branch> GetBranches() => Branches.AsReadOnly();
    public MenuItem? FindMenuItem(string id) => Items.Find(i => i.Id == id);
    public Extra? FindExtra(string id) => Extras.Find(e => e.Id == id);
    public Branch? FindBranch(string id) => Branches.Find(b => b.Id == id);
    public void SaveMenuItem(MenuItem item) => Items[Items.FindIndex(i => i.Id == item.Id)] = item;
    public void SaveExtra(Extra extra) => Extras[Extras.FindIndex(e => e.Id == extra.Id)] = extra;
}
