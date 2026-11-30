namespace PizzaDelivery.Core.Domain;

/// <summary>A topping or add-on that can be added to a menu item (cheese, bacon, sauce…).</summary>
public sealed class Extra
{
    private readonly Dictionary<string, decimal> _ingredients = new(StringComparer.Ordinal);

    /// <param name="ingredients">Ingredient id → amount for one extra on one pizza (not scaled by size).</param>
    public Extra(string id, string name, decimal price, IReadOnlyDictionary<string, decimal>? ingredients = null)
    {
        Id = Guard.NotBlank(id, nameof(id));
        Name = Guard.NotBlank(name, nameof(name));
        Price = Guard.NonNegativePrice(price, nameof(price));

        foreach (var (ingredientId, amount) in ingredients ?? new Dictionary<string, decimal>())
        {
            _ingredients[Guard.NotBlank(ingredientId, nameof(ingredients))] = Guard.Positive(amount, nameof(ingredients));
        }

        Ingredients = _ingredients.AsReadOnly();
    }

    public string Id { get; }
    public string Name { get; }
    public decimal Price { get; }
    public IReadOnlyDictionary<string, decimal> Ingredients { get; }
}
