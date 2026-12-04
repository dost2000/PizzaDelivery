namespace PizzaDelivery.Web.Services;

/// <summary>Who took a photo and under which licence (all photos are from Wikimedia Commons).</summary>
public sealed record PhotoCredit(string ItemId, string Author, string License, string LicenseUrl, string SourceUrl);

/// <summary>Photo of each pizza: wwwroot/images/pizzas/{menu item id}.jpg, with a placeholder for new items.</summary>
public static class PizzaPhotos
{
    public const string Placeholder = "images/pizzas/placeholder.svg";

    public static IReadOnlyList<PhotoCredit> Credits { get; } = new List<PhotoCredit>
    {
        new("margherita", "Valerio Capello", "CC BY-SA 3.0", "https://creativecommons.org/licenses/by-sa/3.0/",
            "https://commons.wikimedia.org/wiki/File:Eq_it-na_pizza-margherita_sep2005_sml.jpg"),
        new("pepperoni", "Andy Li", "CC0", "https://creativecommons.org/publicdomain/zero/1.0/",
            "https://commons.wikimedia.org/wiki/File:Pepperoni_pizza-_boella_co._2024-02-17.jpg"),
        new("four-cheese", "Andy Li", "CC0", "https://creativecommons.org/publicdomain/zero/1.0/",
            "https://commons.wikimedia.org/wiki/File:Four_Cheese_-_Pizza_500_2023-11-10.jpg"),
        new("bbq-chicken", "Zeeshan93", "CC BY-SA 4.0", "https://creativecommons.org/licenses/by-sa/4.0/",
            "https://commons.wikimedia.org/wiki/File:BBQ_CHICKEN_PIZZA.jpg"),
        new("veggie", "Food Recipes", "CC BY 2.0", "https://creativecommons.org/licenses/by/2.0/",
            "https://commons.wikimedia.org/wiki/File:Vegetarian_pizza.jpg"),
    }.AsReadOnly();

    public static string UrlFor(string menuItemId) =>
        Credits.Any(c => c.ItemId == menuItemId) ? $"images/pizzas/{menuItemId}.jpg" : Placeholder;
}

/// <summary>An extra marker on the delivery map (e.g. an active order's address).</summary>
public sealed record MapPoint(PizzaDelivery.Core.Domain.GeoPoint Location, string Label, string Emoji = "📍", string? Link = null);
