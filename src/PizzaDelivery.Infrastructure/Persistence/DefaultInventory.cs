using PizzaDelivery.Core.Domain;

namespace PizzaDelivery.Infrastructure.Persistence;

/// <summary>Stock written to inventory.json on first run. Covers every ingredient of the default menu.</summary>
internal static class DefaultInventory
{
    public static InventoryDocument Create() => new()
    {
        Ingredients =
        [
            Grams("dough", "қамыр", 20_000m),
            Grams("tomato-sauce", "томат тұздығы", 5_000m),
            Grams("cream-sauce", "кілегей тұздығы", 2_000m),
            Grams("bbq-sauce", "барбекю тұздығы", 2_000m),
            Grams("garlic-sauce", "сарымсақ тұздығы", 1_500m),
            Grams("mozzarella", "ірімшік", 8_000m),
            Grams("cheddar", "чеддер", 1_500m),
            Grams("parmesan", "пармезан", 1_500m),
            Grams("blue-cheese", "көк ірімшік", 1_000m),
            Grams("pepperoni", "пепперони шұжығы", 3_000m),
            Grams("chicken", "тауық еті", 3_000m),
            Grams("bacon", "бекон", 1_500m),
            Grams("onion", "пияз", 1_500m),
            Grams("bell-pepper", "болгар бұрышы", 1_500m),
            Grams("tomato", "қызанақ", 2_000m),
            Grams("mushroom", "саңырауқұлақ", 2_000m),
            Grams("jalapeno", "халапеньо", 500m),
            new() { Id = "olives", Name = "зәйтүн", Unit = IngredientUnit.Piece, Stock = 200m },
        ],
    };

    private static IngredientStockDto Grams(string id, string name, decimal stock) =>
        new() { Id = id, Name = name, Unit = IngredientUnit.Gram, Stock = stock };
}
