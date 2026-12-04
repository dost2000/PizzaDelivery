using PizzaDelivery.Core.Domain;

namespace PizzaDelivery.Infrastructure.Persistence;

/// <summary>Menu written to menu.json on first run. Recipe amounts are grams for one Medium pizza.</summary>
internal static class DefaultMenu
{
    private const string PizzaCategory = "Пицца";

    public static MenuDocument Create() => new()
    {
        Items =
        [
            Pizza("margherita", "Маргарита", 2200m, 2900m, 3600m,
                ["extra-cheese", "mushrooms", "jalapeno", "olives", "garlic-sauce"],
                new() { ["dough"] = 250m, ["tomato-sauce"] = 80m, ["mozzarella"] = 150m }),
            Pizza("pepperoni", "Пепперони", 2600m, 3400m, 4200m,
                ["extra-cheese", "jalapeno", "bacon", "garlic-sauce"],
                new() { ["dough"] = 250m, ["tomato-sauce"] = 80m, ["mozzarella"] = 120m, ["pepperoni"] = 90m }),
            Pizza("four-cheese", "Төрт ірімшік", 2900m, 3800m, 4700m,
                ["extra-cheese", "mushrooms", "garlic-sauce"],
                new() { ["dough"] = 250m, ["cream-sauce"] = 70m, ["mozzarella"] = 100m, ["cheddar"] = 50m, ["parmesan"] = 40m, ["blue-cheese"] = 40m }),
            Pizza("bbq-chicken", "Барбекю тауық", 2800m, 3600m, 4500m,
                ["extra-cheese", "mushrooms", "jalapeno", "bacon", "garlic-sauce"],
                new() { ["dough"] = 250m, ["bbq-sauce"] = 70m, ["mozzarella"] = 120m, ["chicken"] = 110m, ["onion"] = 30m }),
            Pizza("veggie", "Вегетариандық", 2400m, 3100m, 3900m,
                ["extra-cheese", "mushrooms", "jalapeno", "olives", "garlic-sauce"],
                new() { ["dough"] = 250m, ["tomato-sauce"] = 80m, ["mozzarella"] = 120m, ["bell-pepper"] = 50m, ["tomato"] = 50m, ["mushroom"] = 40m }),
        ],
        Extras =
        [
            Extra("extra-cheese", "Қосымша ірімшік", 500m, "mozzarella", 50m),
            Extra("mushrooms", "Саңырауқұлақ", 400m, "mushroom", 40m),
            Extra("jalapeno", "Халапеньо", 300m, "jalapeno", 20m),
            Extra("bacon", "Бекон", 600m, "bacon", 40m),
            Extra("olives", "Зәйтүн", 350m, "olives", 8m),
            Extra("garlic-sauce", "Сарымсақ тұздығы", 250m, "garlic-sauce", 30m),
        ],
        Branches = CreateBranches(),
    };

    /// <summary>
    /// Four demo branches spread over Almaty (east-centre, west, south-west, north),
    /// so every district has a branch within delivery range.
    /// </summary>
    public static List<BranchDto> CreateBranches() =>
    [
        Branch("dostyk", "Достық", "Алматы, Достық даңғылы, 85", 43.2345m, 76.9575m),
        Branch("sairan", "Сайран", "Алматы, Төле би көшесі, 286", 43.2440m, 76.8580m),
        Branch("orbita", "Орбита", "Алматы, Навои көшесі, 208", 43.2000m, 76.8920m),
        Branch("raiymbek", "Райымбек", "Алматы, Райымбек даңғылы, 221", 43.2725m, 76.9020m),
    ];

    private static MenuItemDto Pizza(
        string id, string name, decimal small, decimal medium, decimal large,
        List<string> extras, Dictionary<string, decimal> recipe) => new()
    {
        Id = id,
        Name = name,
        Category = PizzaCategory,
        Prices = new() { [PizzaSize.Small] = small, [PizzaSize.Medium] = medium, [PizzaSize.Large] = large },
        AllowedExtraIds = extras,
        Recipe = recipe,
        IsAvailable = true,
    };

    private static ExtraDto Extra(string id, string name, decimal price, string ingredientId, decimal amount) => new()
    {
        Id = id,
        Name = name,
        Price = price,
        Ingredients = new() { [ingredientId] = amount },
    };

    private static BranchDto Branch(string id, string name, string address, decimal latitude, decimal longitude) => new()
    {
        Id = id,
        Name = name,
        Address = address,
        Latitude = latitude,
        Longitude = longitude,
    };
}
