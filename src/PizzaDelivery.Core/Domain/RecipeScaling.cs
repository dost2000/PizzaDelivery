namespace PizzaDelivery.Core.Domain;

/// <summary>
/// MenuItem.Recipe is written for Medium. Other sizes use a multiplier instead of a separate recipe:
/// one source of truth, and the menu file stays small.
/// </summary>
public static class RecipeScaling
{
    public static decimal RecipeFactor(this PizzaSize size) => size switch
    {
        PizzaSize.Small => 0.7m,
        PizzaSize.Medium => 1.0m,
        PizzaSize.Large => 1.4m,
        _ => throw new ArgumentOutOfRangeException(nameof(size), size, "Белгісіз пицца өлшемі."),
    };
}
