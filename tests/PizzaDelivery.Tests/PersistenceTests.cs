using PizzaDelivery.Infrastructure.Persistence;
using PizzaDelivery.Core.Discounts;
using PizzaDelivery.Core.Domain;
using PizzaDelivery.Core.Services;

namespace PizzaDelivery.Tests;

public sealed class PersistenceTests : IDisposable
{
    private static readonly DateTimeOffset Now = new(2026, 11, 30, 12, 0, 0, TimeSpan.Zero);

    private readonly TempDirectory _dir = new();
    private readonly CartService _cart = new();
    private readonly PricingService _pricing = new(DiscountRuleCatalog.CreateDefault());

    private string MenuPath => _dir.File("menu.json");
    private string OrdersPath => _dir.File("orders.json");

    public void Dispose() => _dir.Dispose();

    [Fact]
    public void MenuPriceChange_DoesNotChangeOldOrderAfterReload()
    {
        var menu = new JsonMenuRepository(MenuPath);
        var orders = new JsonOrderRepository(OrdersPath);
        var pizza = menu.FindMenuItem("margherita")!;
        var cheese = menu.FindExtra("extra-cheese")!;
        var delivery = new ZoneSnapshot("sairan", "Сайран", 1500m, null,
            new DeliveryRoute("Алматы, Төле би көшесі, 286", new GeoPoint(43.244m, 76.858m), new GeoPoint(43.2271m, 76.8501m), 2.6m, 30));

        var order = new Order("P-20261130-0001", Now, "Айгерім", "+77001234567", "Абай 1", delivery);
        order.AddLine(_cart.CreateLine(pizza, PizzaSize.Medium, [cheese], 2));
        orders.Add(order);
        var priceBefore = _pricing.Calculate(order);

        // Change the menu: new name and price for the pizza, new price for the extra and the zone stays.
        menu.SaveMenuItem(new MenuItem(
            pizza.Id, "Маргарита (жаңа)", pizza.Category,
            new Dictionary<PizzaSize, decimal> { [PizzaSize.Medium] = 9999m },
            pizza.AllowedExtraIds, pizza.Recipe));
        menu.SaveExtra(new Extra(cheese.Id, cheese.Name, 1500m));

        var reloadedMenu = new JsonMenuRepository(MenuPath);
        var reloadedOrder = new JsonOrderRepository(OrdersPath).GetByNumber(order.Number)!;

        // The menu change itself was saved...
        Assert.Equal(9999m, reloadedMenu.FindMenuItem("margherita")!.GetPrice(PizzaSize.Medium));
        Assert.Equal(1500m, reloadedMenu.FindExtra("extra-cheese")!.Price);

        // ...but the old order keeps its snapshots.
        var line = Assert.Single(reloadedOrder.Lines);
        Assert.Equal("Маргарита", line.ItemNameSnapshot);
        Assert.Equal(2900m, line.UnitPriceSnapshot);
        Assert.Equal(500m, Assert.Single(line.Extras).Price);
        Assert.Equal(priceBefore, _pricing.Calculate(reloadedOrder));
        Assert.Equal(8300m, priceBefore.Total); // (2900 + 500) * 2 + 1500 delivery (no free-delivery threshold)
    }

    [Fact]
    public void Order_RoundTrip_KeepsAllPrivateState()
    {
        var orders = new JsonOrderRepository(OrdersPath);
        var statusService = new OrderStatusService(new FixedTimeProvider(Now.AddMinutes(10)));
        var order = TestOrders.Create(TestOrders.Zone(fee: 800m, freeFrom: 7000m), createdAt: Now);
        order.AddLine(3000m, 2, new ExtraSnapshot("bacon", "Бекон", 600m));
        new DiscountService(DiscountRuleCatalog.CreateDefault()).ApplyCode(order, "PIZZA10");
        orders.Add(order);
        statusService.ChangeStatus(order, OrderStatus.Preparing, "Асханаға жіберілді");
        orders.Update(order);

        var loaded = new JsonOrderRepository(OrdersPath).GetByNumber(order.Number)!;

        Assert.Equal(order.Number, loaded.Number);
        Assert.Equal(order.CreatedAt, loaded.CreatedAt);
        Assert.Equal(order.CustomerName, loaded.CustomerName);
        Assert.Equal(order.Phone, loaded.Phone);
        Assert.Equal(order.AddressSnapshot, loaded.AddressSnapshot);
        Assert.Equal(order.ZoneSnapshot, loaded.ZoneSnapshot);
        Assert.Equal(OrderStatus.Preparing, loaded.Status);
        Assert.Equal("PIZZA10", loaded.AppliedDiscountCode);
        Assert.Equal(order.History, loaded.History);

        var line = Assert.Single(loaded.Lines);
        Assert.Equal(order.Lines[0].Id, line.Id);
        Assert.Equal(PizzaSize.Medium, line.Size);
        Assert.Equal(2, line.Quantity);
        Assert.Equal(order.Lines[0].Extras, line.Extras);
        Assert.Equal(_pricing.Calculate(order), _pricing.Calculate(loaded));
    }

    [Fact]
    public void StatusChange_IsSavedAutomatically()
    {
        var orders = new JsonOrderRepository(OrdersPath);
        var statusService = new OrderStatusService(new FixedTimeProvider(Now));
        using var autoSaver = new OrderAutoSaver(statusService, orders);
        var order = TestOrders.Create(createdAt: Now);
        order.AddLine(2000m);
        orders.Add(order);

        statusService.ChangeStatus(order, OrderStatus.Preparing);
        statusService.ChangeStatus(order, OrderStatus.Cancelled, "Клиент бас тартты");

        var loaded = new JsonOrderRepository(OrdersPath).GetByNumber(order.Number)!;
        Assert.Equal(OrderStatus.Cancelled, loaded.Status);
        Assert.Equal("Клиент бас тартты", loaded.History[^1].Reason);
    }

    [Fact]
    public void AutoSaver_AfterDispose_DoesNotSave()
    {
        var orders = new JsonOrderRepository(OrdersPath);
        var statusService = new OrderStatusService();
        var order = TestOrders.Create();
        orders.Add(order);

        new OrderAutoSaver(statusService, orders).Dispose();
        statusService.ChangeStatus(order, OrderStatus.Cancelled);

        Assert.Equal(OrderStatus.New, new JsonOrderRepository(OrdersPath).GetByNumber(order.Number)!.Status);
    }

    [Fact]
    public void Write_IsAtomic_NoTempFileLeft_EnumsAsStrings_KazakhReadable()
    {
        var orders = new JsonOrderRepository(OrdersPath);
        Directory.CreateDirectory(_dir.Path);
        File.WriteAllText(OrdersPath + ".tmp", "stale garbage from a crash");
        var order = TestOrders.Create();
        order.AddLine(2000m);

        orders.Add(order);

        Assert.False(File.Exists(OrdersPath + ".tmp"));
        var json = File.ReadAllText(OrdersPath);
        Assert.Contains("\"status\": \"New\"", json);
        Assert.Contains("\"size\": \"Medium\"", json);
        Assert.Contains("Маргарита", json);
        Assert.Contains("\n  ", json); // indented
    }

    [Fact]
    public void ActiveQueue_IsRestoredAfterReload()
    {
        var orders = new JsonOrderRepository(OrdersPath);
        var statusService = new OrderStatusService();
        AddOrder(orders, "P-20261130-0003", Now.AddMinutes(3), statusService, OrderStatus.Preparing);
        AddOrder(orders, "P-20261130-0001", Now.AddMinutes(1), statusService, OrderStatus.Delivered);
        AddOrder(orders, "P-20261130-0002", Now.AddMinutes(2), statusService, OrderStatus.New);
        AddOrder(orders, "P-20261130-0004", Now.AddMinutes(4), statusService, OrderStatus.Cancelled);

        var active = new OrderQueryService(new JsonOrderRepository(OrdersPath), TimeZoneInfo.Utc).GetActive();

        Assert.Equal(["P-20261130-0002", "P-20261130-0003"], active.Select(o => o.Number));
    }

    [Fact]
    public void OrderNumber_ContinuesFromDailyMaximum_AfterRestart()
    {
        var orders = new JsonOrderRepository(OrdersPath);
        orders.Add(TestOrders.Create(number: "P-20261130-0001"));
        orders.Add(TestOrders.Create(number: "P-20261130-0007"));
        orders.Add(TestOrders.Create(number: "P-20261129-0042"));

        var restarted = new JsonOrderRepository(OrdersPath);
        var today = new OrderNumberGenerator(restarted, new FixedTimeProvider(Now));
        var tomorrow = new OrderNumberGenerator(restarted, new FixedTimeProvider(Now.AddDays(1)));

        Assert.Equal("P-20261130-0008", today.Next());
        Assert.Equal("P-20261201-0001", tomorrow.Next());

        restarted.Add(TestOrders.Create(number: today.Next()));
        Assert.Equal("P-20261130-0009", new OrderNumberGenerator(new JsonOrderRepository(OrdersPath), new FixedTimeProvider(Now)).Next());
    }

    [Fact]
    public void Add_DuplicateNumber_Throws_Update_Unknown_Throws()
    {
        var orders = new JsonOrderRepository(OrdersPath);
        orders.Add(TestOrders.Create(number: "P-20261130-0001"));

        Assert.Throws<InvalidOperationException>(() => orders.Add(TestOrders.Create(number: "p-20261130-0001")));
        Assert.Throws<InvalidOperationException>(() => orders.Update(TestOrders.Create(number: "P-20261130-0099")));
        Assert.Single(new JsonOrderRepository(OrdersPath).GetAll());
    }

    [Fact]
    public void Menu_IsSeededWhenMissing()
    {
        var menu = new JsonMenuRepository(MenuPath);

        Assert.True(File.Exists(MenuPath));
        Assert.InRange(menu.GetMenuItems().Count, 4, 5);
        Assert.All(menu.GetMenuItems(), item =>
        {
            Assert.Equal(3, item.Prices.Count);
            Assert.NotEmpty(item.Recipe);
            Assert.All(item.AllowedExtraIds, id => Assert.NotNull(menu.FindExtra(id)));
        });
        Assert.InRange(menu.GetExtras().Count, 5, 6);
        Assert.Equal(4, menu.GetBranches().Count);

        var reloaded = new JsonMenuRepository(MenuPath);
        Assert.Equal(menu.GetMenuItems().Select(i => i.Id), reloaded.GetMenuItems().Select(i => i.Id));
    }

    [Fact]
    public void CorruptOrInvalidFile_ThrowsInvalidData()
    {
        Directory.CreateDirectory(_dir.Path);

        File.WriteAllText(OrdersPath, "{ not json");
        Assert.Throws<InvalidDataException>(() => new JsonOrderRepository(OrdersPath));

        // Valid JSON, but the status does not match the history.
        File.WriteAllText(OrdersPath, """
            [{ "number": "P-1", "createdAt": "2026-11-30T12:00:00+00:00", "customerName": "А", "phone": "1",
               "address": "Б", "zone": { "zoneId": "z", "name": "З", "fee": 0 }, "status": "Delivered",
               "lines": [], "history": [{ "status": "New", "changedAt": "2026-11-30T12:00:00+00:00" }] }]
            """);
        Assert.Throws<InvalidDataException>(() => new JsonOrderRepository(OrdersPath));
    }

    private static void AddOrder(
        JsonOrderRepository orders, string number, DateTimeOffset createdAt,
        OrderStatusService statusService, OrderStatus target)
    {
        var order = TestOrders.Create(number: number, createdAt: createdAt);
        order.AddLine(2000m);
        var path = target switch
        {
            OrderStatus.New => Array.Empty<OrderStatus>(),
            OrderStatus.Preparing => [OrderStatus.Preparing],
            OrderStatus.Delivered => [OrderStatus.Preparing, OrderStatus.OnTheWay, OrderStatus.Delivered],
            OrderStatus.Cancelled => [OrderStatus.Cancelled],
            _ => throw new ArgumentOutOfRangeException(nameof(target)),
        };
        foreach (var status in path)
        {
            statusService.ChangeStatus(order, status);
        }

        orders.Add(order);
    }
}
