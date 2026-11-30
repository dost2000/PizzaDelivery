using PizzaDelivery.Core.Domain;

namespace PizzaDelivery.Tests;

public class MenuModelTests
{
    [Fact]
    public void MenuItem_NeedsAtLeastOneSize()
    {
        Assert.Throws<ArgumentException>(() => new MenuItem("x", "X", "Пицца", new Dictionary<PizzaSize, decimal>()));
    }

    [Fact]
    public void MenuItem_RejectsNegativePrice_AndBlankName()
    {
        var negative = new Dictionary<PizzaSize, decimal> { [PizzaSize.Medium] = -1m };
        var ok = new Dictionary<PizzaSize, decimal> { [PizzaSize.Medium] = 1000m };

        Assert.Throws<ArgumentOutOfRangeException>(() => new MenuItem("x", "X", "Пицца", negative));
        Assert.Throws<ArgumentException>(() => new MenuItem("x", "  ", "Пицца", ok));
    }

    [Fact]
    public void MenuItem_CopiesInputCollections()
    {
        var prices = new Dictionary<PizzaSize, decimal> { [PizzaSize.Medium] = 1000m };
        var extras = new List<string> { "cheese" };
        var item = new MenuItem("x", "X", "Пицца", prices, extras);

        prices[PizzaSize.Medium] = 1m;
        prices[PizzaSize.Large] = 2m;
        extras.Add("bacon");

        Assert.Equal(1000m, item.GetPrice(PizzaSize.Medium));
        Assert.False(item.HasSize(PizzaSize.Large));
        Assert.Equal(["cheese"], item.AllowedExtraIds);
    }

    [Fact]
    public void Extra_And_Zone_Validate()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Extra("x", "X", -1m));
        Assert.Throws<ArgumentException>(() => new Extra("", "X", 1m));
        Assert.Throws<ArgumentOutOfRangeException>(() => new DeliveryZone("z", "З", -1m, null, 30));
        Assert.Throws<ArgumentOutOfRangeException>(() => new DeliveryZone("z", "З", 800m, null, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => new ZoneSnapshot("z", "З", 800m, -5m));
    }

    [Theory]
    [InlineData(6999, 800)]
    [InlineData(7000, 0)]
    public void Zone_FreeDeliveryFromThreshold(int subtotal, int expectedFee)
    {
        var zone = new DeliveryZone("center", "Орталық", 800m, 7000m, 30);

        Assert.Equal(expectedFee, zone.GetFee(subtotal));
        Assert.Equal(expectedFee, ZoneSnapshot.From(zone).GetFee(subtotal));
    }
}
