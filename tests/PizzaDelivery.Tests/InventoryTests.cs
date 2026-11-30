using PizzaDelivery.Infrastructure.Persistence;
using PizzaDelivery.Core.Domain;
using PizzaDelivery.Core.Exceptions;
using PizzaDelivery.Core.Repositories;
using PizzaDelivery.Core.Services;

namespace PizzaDelivery.Tests;

/// <summary>
/// Menu: Маргарита, recipe (Medium) dough 200 g + mozzarella 100 g; extra cheese = mozzarella 50 g.
/// Stock: dough 1000 g, mozzarella 300 g.
/// </summary>
public sealed class InventoryTests : IDisposable
{
    private readonly InMemoryMenuRepository _menu = new();
    private readonly InMemoryInventoryRepository _stockRepo;
    private readonly InventoryService _inventory;
    private readonly OrderStatusService _status;
    private readonly CartService _cart = new();
    private readonly List<OrderStatusChangedEventArgs> _events = [];
    private readonly TempDirectory _dir = new();

    public InventoryTests()
    {
        _menu.Items.Add(Margherita(dough: 200m, cheese: 100m));
        _menu.Extras.Add(new Extra("extra-cheese", "Қосымша ірімшік", 500m,
            new Dictionary<string, decimal> { ["mozzarella"] = 50m }));

        _stockRepo = new InMemoryInventoryRepository(new Inventory(
            [new Ingredient("dough", "қамыр", IngredientUnit.Gram), new Ingredient("mozzarella", "ірімшік", IngredientUnit.Gram)],
            new Dictionary<string, decimal> { ["dough"] = 1000m, ["mozzarella"] = 300m }));

        _inventory = new InventoryService(_stockRepo, _menu);
        _status = new OrderStatusService(hooks: [new InventoryStatusHook(_inventory)]);
        _status.StatusChanged += (_, e) => _events.Add(e);
    }

    private Inventory Stock => _stockRepo.Get();

    public void Dispose() => _dir.Dispose();

    [Fact]
    public void NotEnoughStock_NoReservation_NoTransition()
    {
        // Large ×1.4: mozzarella (140 + 50 extra) × 2 = 380 > 300
        var order = OrderWith(PizzaSize.Large, quantity: 2, withCheese: true);

        var ex = Assert.Throws<OutOfStockException>(() => _status.ChangeStatus(order, OrderStatus.Preparing));

        var shortage = Assert.Single(ex.Shortages);
        Assert.Equal("mozzarella", shortage.IngredientId);
        Assert.Equal(380m, shortage.Required);
        Assert.Equal(300m, shortage.Available);
        Assert.Contains("ірімшік", ex.Message);

        Assert.Equal(OrderStatus.New, order.Status);
        Assert.Single(order.History);
        Assert.Empty(_events);
        Assert.Equal(1000m, Stock.GetStock("dough")); // nothing taken, not even the dough that was enough
        Assert.Equal(300m, Stock.GetStock("mozzarella"));
        Assert.False(Stock.HasReservation(order.Number));
        Assert.Equal(0, _stockRepo.SaveCount);
    }

    [Fact]
    public void EnoughStock_ReservesOnPreparing()
    {
        var order = OrderWith(PizzaSize.Medium, quantity: 1, withCheese: true); // dough 200, mozzarella 150

        _status.ChangeStatus(order, OrderStatus.Preparing);

        Assert.Equal(OrderStatus.Preparing, order.Status);
        Assert.Equal(800m, Stock.GetStock("dough"));
        Assert.Equal(150m, Stock.GetStock("mozzarella"));
        Assert.Equal(150m, Stock.GetReserved("mozzarella"));
        Assert.True(Stock.HasReservation(order.Number));
        Assert.Equal(1, _stockRepo.SaveCount);
    }

    [Fact]
    public void CancelFromPreparing_ReturnsStock()
    {
        var order = OrderWith(PizzaSize.Medium, quantity: 1, withCheese: true);
        _status.ChangeStatus(order, OrderStatus.Preparing);

        _status.ChangeStatus(order, OrderStatus.Cancelled, "Клиент бас тартты");

        Assert.Equal(1000m, Stock.GetStock("dough"));
        Assert.Equal(300m, Stock.GetStock("mozzarella"));
        Assert.False(Stock.HasReservation(order.Number));
    }

    [Fact]
    public void CancelFromNew_DoesNotTouchStock()
    {
        var order = OrderWith(PizzaSize.Medium, quantity: 1, withCheese: false);

        _status.ChangeStatus(order, OrderStatus.Cancelled);

        Assert.Equal(1000m, Stock.GetStock("dough"));
        Assert.Equal(0, _stockRepo.SaveCount);
    }

    [Fact]
    public void Release_ReturnsWhatWasReserved_EvenIfRecipeChanged()
    {
        var order = OrderWith(PizzaSize.Medium, quantity: 1, withCheese: false); // dough 200, mozzarella 100
        _status.ChangeStatus(order, OrderStatus.Preparing);

        _menu.Items[0] = Margherita(dough: 999m, cheese: 999m); // recipe changed while cooking

        _status.ChangeStatus(order, OrderStatus.Cancelled);

        Assert.Equal(1000m, Stock.GetStock("dough"));
        Assert.Equal(300m, Stock.GetStock("mozzarella"));
    }

    [Fact]
    public void OnTheWay_UsesReservation_StockStaysTaken()
    {
        var order = OrderWith(PizzaSize.Medium, quantity: 1, withCheese: false);

        _status.ChangeStatus(order, OrderStatus.Preparing);
        _status.ChangeStatus(order, OrderStatus.OnTheWay);
        _status.ChangeStatus(order, OrderStatus.Delivered);

        Assert.Equal(800m, Stock.GetStock("dough"));
        Assert.Equal(200m, Stock.GetStock("mozzarella"));
        Assert.False(Stock.HasReservation(order.Number));
        Assert.Equal(0m, Stock.GetReserved("mozzarella"));
    }

    [Fact]
    public void SecondOrder_FailsWhenFirstTookTheStock()
    {
        var first = OrderWith(PizzaSize.Medium, quantity: 2, withCheese: false, number: "P-1"); // mozzarella 200
        var second = OrderWith(PizzaSize.Medium, quantity: 2, withCheese: false, number: "P-2");

        _status.ChangeStatus(first, OrderStatus.Preparing);

        Assert.Throws<OutOfStockException>(() => _status.ChangeStatus(second, OrderStatus.Preparing));
        Assert.Equal(OrderStatus.New, second.Status);
        Assert.Equal(100m, Stock.GetStock("mozzarella"));
    }

    [Fact]
    public void Reserve_TwiceForSameOrder_TakesOnce()
    {
        var order = OrderWith(PizzaSize.Medium, quantity: 1, withCheese: false);

        _inventory.Reserve(order);
        _inventory.Reserve(order);

        Assert.Equal(800m, Stock.GetStock("dough"));
    }

    [Theory]
    [InlineData(PizzaSize.Small, 140, 70)]
    [InlineData(PizzaSize.Medium, 200, 100)]
    [InlineData(PizzaSize.Large, 280, 140)]
    public void Requirement_IsScaledBySize(PizzaSize size, int dough, int cheese)
    {
        var need = _inventory.CalculateRequirement(_menu.Items[0], size, [], 1);

        Assert.Equal(dough, need["dough"]);
        Assert.Equal(cheese, need["mozzarella"]);
    }

    [Fact]
    public void CheckAvailability_ListsMissingIngredients()
    {
        var shortages = _inventory.CheckAvailability(_menu.Items[0], PizzaSize.Large, [_menu.Extras[0]], 2);

        var shortage = Assert.Single(shortages);
        Assert.Equal("ірімшік", shortage.Name);
        Assert.Equal(80m, shortage.Missing);
        Assert.Empty(_inventory.CheckAvailability(_menu.Items[0], PizzaSize.Medium, [], 1));
    }

    [Fact]
    public void UnavailableMenuItems_AreThoseThatCannotBeMadeEvenSmall()
    {
        // Small needs 0.7 × 500 = 350 g mozzarella > 300
        _menu.Items.Add(new MenuItem("four-cheese", "Төрт ірімшік", "Пицца",
            new Dictionary<PizzaSize, decimal> { [PizzaSize.Small] = 2900m, [PizzaSize.Medium] = 3800m },
            recipe: new Dictionary<string, decimal> { ["dough"] = 200m, ["mozzarella"] = 500m }));

        var unavailable = Assert.Single(_inventory.GetUnavailableMenuItems());

        Assert.Equal("four-cheese", unavailable.Item.Id);
        Assert.Equal(PizzaSize.Small, unavailable.CheckedSize);
        Assert.Equal("ірімшік", Assert.Single(unavailable.Shortages).Name);
    }

    [Fact]
    public void Restock_AddsAmount_AndRejectsNonPositive()
    {
        _inventory.Restock("mozzarella", 200m);

        Assert.Equal(500m, Stock.GetStock("mozzarella"));
        Assert.Throws<ArgumentOutOfRangeException>(() => _inventory.Restock("mozzarella", 0m));
        Assert.Throws<ArgumentException>(() => _inventory.Restock("unknown", 10m));
    }

    [Fact]
    public void FailedSave_UndoesReservation_AndBlocksTransition()
    {
        var order = OrderWith(PizzaSize.Medium, quantity: 1, withCheese: false);
        _stockRepo.FailNextSave = true;

        Assert.Throws<IOException>(() => _status.ChangeStatus(order, OrderStatus.Preparing));

        Assert.Equal(OrderStatus.New, order.Status);
        Assert.Equal(1000m, Stock.GetStock("dough"));
        Assert.False(Stock.HasReservation(order.Number));
    }

    [Fact]
    public void JsonRepository_RoundTripsStockAndReservations()
    {
        var path = _dir.File("inventory.json");
        var repo = new JsonInventoryRepository(path); // creates the default stock
        var service = new InventoryService(repo, _menu);
        var before = repo.Get().GetStock("mozzarella");
        var order = OrderWith(PizzaSize.Medium, quantity: 1, withCheese: true);

        service.Reserve(order);
        service.Restock("dough", 50m);

        var reloaded = new JsonInventoryRepository(path).Get();
        Assert.Equal(before - 150m, reloaded.GetStock("mozzarella"));
        Assert.True(reloaded.HasReservation(order.Number));
        Assert.Equal(150m, reloaded.GetReserved("mozzarella"));
        Assert.Equal(IngredientUnit.Piece, reloaded.FindIngredient("olives")!.Unit);

        new InventoryService(new JsonInventoryRepository(path), _menu).Release(order);
        Assert.Equal(before, new JsonInventoryRepository(path).Get().GetStock("mozzarella"));
    }

    [Fact]
    public void DefaultStock_CoversEveryIngredientOfDefaultMenu()
    {
        var menu = new JsonMenuRepository(_dir.File("menu.json"));
        var stock = new JsonInventoryRepository(_dir.File("inventory.json")).Get();

        var used = menu.GetMenuItems().SelectMany(i => i.Recipe.Keys)
            .Concat(menu.GetExtras().SelectMany(e => e.Ingredients.Keys))
            .Distinct();

        Assert.All(used, id => Assert.NotNull(stock.FindIngredient(id)));
        Assert.Empty(new InventoryService(new JsonInventoryRepository(_dir.File("inventory.json")), menu)
            .GetUnavailableMenuItems());
    }

    private static MenuItem Margherita(decimal dough, decimal cheese) => new(
        "margherita", "Маргарита", "Пицца",
        new Dictionary<PizzaSize, decimal> { [PizzaSize.Small] = 2200m, [PizzaSize.Medium] = 2900m, [PizzaSize.Large] = 3600m },
        ["extra-cheese"],
        new Dictionary<string, decimal> { ["dough"] = dough, ["mozzarella"] = cheese });

    private Order OrderWith(PizzaSize size, int quantity, bool withCheese, string number = "P-20261130-0001")
    {
        var order = TestOrders.Create(number: number);
        order.AddLine(_cart.CreateLine(_menu.Items[0], size, withCheese ? [_menu.Extras[0]] : [], quantity));
        return order;
    }
}

internal sealed class InMemoryMenuRepository : IMenuRepository
{
    public List<MenuItem> Items { get; } = [];
    public List<Extra> Extras { get; } = [];
    public List<DeliveryZone> Zones { get; } = [];

    public IReadOnlyList<MenuItem> GetMenuItems() => Items.AsReadOnly();
    public IReadOnlyList<Extra> GetExtras() => Extras.AsReadOnly();
    public IReadOnlyList<DeliveryZone> GetZones() => Zones.AsReadOnly();
    public MenuItem? FindMenuItem(string id) => Items.Find(i => i.Id == id);
    public Extra? FindExtra(string id) => Extras.Find(e => e.Id == id);
    public DeliveryZone? FindZone(string id) => Zones.Find(z => z.Id == id);
    public void SaveMenuItem(MenuItem item) => Items[Items.FindIndex(i => i.Id == item.Id)] = item;
    public void SaveExtra(Extra extra) => Extras[Extras.FindIndex(e => e.Id == extra.Id)] = extra;
}

internal sealed class InMemoryInventoryRepository(Inventory inventory) : IInventoryRepository
{
    public int SaveCount { get; private set; }

    public bool FailNextSave { get; set; }

    public Inventory Get() => inventory;

    public void Save(Inventory value)
    {
        if (FailNextSave)
        {
            FailNextSave = false;
            throw new IOException("Диск толы.");
        }

        SaveCount++;
    }
}
