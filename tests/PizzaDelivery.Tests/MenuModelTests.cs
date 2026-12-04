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
    public void Extra_Branch_And_Snapshot_Validate()
    {
        var point = new GeoPoint(43.25m, 76.9m);
        Assert.Throws<ArgumentOutOfRangeException>(() => new Extra("x", "X", -1m));
        Assert.Throws<ArgumentException>(() => new Extra("", "X", 1m));
        Assert.Throws<ArgumentException>(() => new Branch("b", " ", "Алматы", point));
        Assert.Throws<ArgumentNullException>(() => new Branch("b", "Б", "Алматы", null!));
        Assert.Throws<ArgumentOutOfRangeException>(() => new ZoneSnapshot("z", "З", 800m, -5m));
        Assert.Throws<ArgumentOutOfRangeException>(() => new DeliveryRoute("Алматы", point, point, -1m, 30));
        Assert.Throws<ArgumentOutOfRangeException>(() => new DeliveryRoute("Алматы", point, point, 1m, 0));
    }

    [Theory]
    [InlineData(6999, 800)]
    [InlineData(7000, 0)]
    public void Snapshot_FreeDeliveryFromThreshold(int subtotal, int expectedFee) =>
        Assert.Equal(expectedFee, new ZoneSnapshot("dostyk", "Достық", 800m, 7000m).GetFee(subtotal));

    [Theory]
    [InlineData(PizzaSize.Small, 340)]  // 480 g × 0.7 = 336 → 340
    [InlineData(PizzaSize.Medium, 480)] // 250 + 80 + 150
    [InlineData(PizzaSize.Large, 670)]  // 480 g × 1.4 = 672 → 670
    public void Weight_IsRecipeTimesSizeFactor_RoundedTo10Grams(PizzaSize size, int expected)
    {
        var item = new MenuItem("margherita", "Маргарита", "Пицца",
            new Dictionary<PizzaSize, decimal> { [PizzaSize.Small] = 1m, [PizzaSize.Medium] = 1m, [PizzaSize.Large] = 1m },
            recipe: new Dictionary<string, decimal> { ["dough"] = 250m, ["tomato-sauce"] = 80m, ["mozzarella"] = 150m });

        Assert.Equal(expected, item.GetWeightGrams(size));
    }

    [Fact]
    public void Weight_IsNull_WithoutRecipeOrSize()
    {
        var noRecipe = new MenuItem("cola", "Кола", "Сусын", new Dictionary<PizzaSize, decimal> { [PizzaSize.Medium] = 500m });
        Assert.Null(noRecipe.GetWeightGrams(PizzaSize.Medium));
        Assert.Null(noRecipe.GetWeightGrams(PizzaSize.Large));
    }
}
