using PizzaDelivery.Core.Domain;
using PizzaDelivery.Core.Exceptions;
using PizzaDelivery.Core.Services;

namespace PizzaDelivery.Tests;

public class CartServiceTests
{
    private readonly CartService _cart = new();
    private readonly Extra _cheese = new("extra-cheese", "Қосымша ірімшік", 500m);
    private readonly Extra _bacon = new("bacon", "Бекон", 600m);

    [Fact]
    public void CreateLine_CopiesMenuDataAsSnapshot()
    {
        var pepperoni = Pepperoni(large: 4200m);

        var line = _cart.CreateLine(pepperoni, PizzaSize.Large, [_cheese], 2);

        Assert.Equal("pepperoni", line.MenuItemId);
        Assert.Equal("Пепперони", line.ItemNameSnapshot);
        Assert.Equal(PizzaSize.Large, line.Size);
        Assert.Equal(4200m, line.UnitPriceSnapshot);
        Assert.Equal([new ExtraSnapshot("extra-cheese", "Қосымша ірімшік", 500m)], line.Extras);
        Assert.Equal(9400m, line.LineTotal);
    }

    [Fact]
    public void Snapshot_DoesNotFollowLaterMenuChanges()
    {
        var line = _cart.CreateLine(Pepperoni(large: 4200m), PizzaSize.Large, [_cheese], 1);

        // The menu now has a new item object with another price; the line keeps no reference to the old one.
        _ = Pepperoni(large: 9999m);

        Assert.Equal(4200m, line.UnitPriceSnapshot);
        Assert.DoesNotContain(typeof(OrderLine).GetProperties(), p => p.PropertyType == typeof(MenuItem));
    }

    [Fact]
    public void StopListedItem_IsRejected()
    {
        var item = Pepperoni();
        item.SetAvailability(false);

        Assert.Throws<MenuItemUnavailableException>(() => _cart.CreateLine(item, PizzaSize.Medium, [], 1));
        Assert.Throws<MenuItemUnavailableException>(() => _cart.EnsureCanOrder(item));
    }

    [Fact]
    public void ExtraNotInAllowedList_IsRejected()
    {
        var ex = Assert.Throws<ExtraNotAllowedException>(
            () => _cart.CreateLine(Pepperoni(), PizzaSize.Medium, [new Extra("olives", "Зәйтүн", 350m)], 1));

        Assert.Equal("Зәйтүн", ex.ExtraName);
    }

    [Fact]
    public void SizeNotOffered_IsRejected()
    {
        var onlyMedium = new MenuItem("x", "X", "Пицца", new Dictionary<PizzaSize, decimal> { [PizzaSize.Medium] = 1000m });

        Assert.Throws<SizeNotAvailableException>(() => _cart.CreateLine(onlyMedium, PizzaSize.Large, [], 1));
    }

    [Fact]
    public void NonPositiveQuantity_IsRejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => _cart.CreateLine(Pepperoni(), PizzaSize.Medium, [], 0));
    }

    [Fact]
    public void ChangeLineExtras_ChecksAgainstLinesMenuItem()
    {
        var pepperoni = Pepperoni();
        var order = TestOrders.Create();
        var line = _cart.CreateLine(pepperoni, PizzaSize.Medium, [_cheese], 1);
        order.AddLine(line);

        _cart.ChangeLineExtras(order, line.Id, pepperoni, [_bacon]);
        Assert.Equal("bacon", Assert.Single(line.Extras).ExtraId);

        Assert.Throws<ExtraNotAllowedException>(
            () => _cart.ChangeLineExtras(order, line.Id, pepperoni, [new Extra("olives", "Зәйтүн", 350m)]));
        var other = new MenuItem("veggie", "Вегетариандық", "Пицца",
            new Dictionary<PizzaSize, decimal> { [PizzaSize.Medium] = 3100m }, ["bacon"]);
        Assert.Throws<ArgumentException>(() => _cart.ChangeLineExtras(order, line.Id, other, [_bacon]));
    }

    private static MenuItem Pepperoni(decimal large = 4200m) => new(
        "pepperoni", "Пепперони", "Пицца",
        new Dictionary<PizzaSize, decimal> { [PizzaSize.Small] = 2600m, [PizzaSize.Medium] = 3400m, [PizzaSize.Large] = large },
        ["extra-cheese", "bacon"]);
}
