using PizzaDelivery.Core.Exceptions;

namespace PizzaDelivery.Core.Domain;

public sealed class MenuItem
{
    private readonly Dictionary<PizzaSize, decimal> _prices = new();
    private readonly List<string> _allowedExtraIds;
    private readonly Dictionary<string, decimal> _recipe = new(StringComparer.Ordinal);

    /// <param name="prices">Price per size; at least one size is required.</param>
    /// <param name="allowedExtraIds">Ids of <see cref="Extra"/> items that may be added to this item.</param>
    /// <param name="recipe">Ingredient id → amount used for one item (for the future ingredient stock).</param>
    public MenuItem(
        string id,
        string name,
        string category,
        IReadOnlyDictionary<PizzaSize, decimal> prices,
        IEnumerable<string>? allowedExtraIds = null,
        IReadOnlyDictionary<string, decimal>? recipe = null,
        bool isAvailable = true)
    {
        Id = Guard.NotBlank(id, nameof(id));
        Name = Guard.NotBlank(name, nameof(name));
        Category = Guard.NotBlank(category, nameof(category));

        ArgumentNullException.ThrowIfNull(prices);
        if (prices.Count == 0)
        {
            throw new ArgumentException("Кемінде бір өлшемнің бағасы көрсетілуі тиіс.", nameof(prices));
        }

        foreach (var (size, price) in prices)
        {
            if (!Enum.IsDefined(size))
            {
                throw new ArgumentOutOfRangeException(nameof(prices), size, "Белгісіз пицца өлшемі.");
            }

            _prices[size] = Guard.NonNegativePrice(price, nameof(prices));
        }

        _allowedExtraIds = (allowedExtraIds ?? Enumerable.Empty<string>())
            .Select(extraId => Guard.NotBlank(extraId, nameof(allowedExtraIds)))
            .Distinct(StringComparer.Ordinal)
            .ToList();

        foreach (var (ingredientId, amount) in recipe ?? new Dictionary<string, decimal>())
        {
            _recipe[Guard.NotBlank(ingredientId, nameof(recipe))] = Guard.Positive(amount, nameof(recipe));
        }

        Prices = _prices.AsReadOnly();
        AllowedExtraIds = _allowedExtraIds.AsReadOnly();
        Recipe = _recipe.AsReadOnly();
        IsAvailable = isAvailable;
    }

    public string Id { get; }
    public string Name { get; }
    public string Category { get; }
    public IReadOnlyDictionary<PizzaSize, decimal> Prices { get; }
    public IReadOnlyList<string> AllowedExtraIds { get; }
    public IReadOnlyDictionary<string, decimal> Recipe { get; }

    /// <summary>False when the item is on the stop list.</summary>
    public bool IsAvailable { get; private set; }

    public bool HasSize(PizzaSize size) => _prices.ContainsKey(size);

    /// <summary>
    /// Weight of one pizza of the given size in grams: sum of the recipe (grams, for Medium) × size factor,
    /// rounded to 10 g. Null when the size is not sold or the item has no recipe.
    /// </summary>
    public int? GetWeightGrams(PizzaSize size)
    {
        if (!HasSize(size) || _recipe.Count == 0)
        {
            return null;
        }

        var grams = _recipe.Values.Sum() * size.RecipeFactor();
        return (int)(Math.Round(grams / 10m, MidpointRounding.AwayFromZero) * 10m);
    }

    /// <summary>Ingredients for one item of the given size: Recipe (Medium) × size factor.</summary>
    public IReadOnlyDictionary<string, decimal> GetIngredients(PizzaSize size)
    {
        var factor = size.RecipeFactor();
        return _recipe.ToDictionary(r => r.Key, r => r.Value * factor, StringComparer.Ordinal).AsReadOnly();
    }

    public decimal GetPrice(PizzaSize size) =>
        _prices.TryGetValue(size, out var price)
            ? price
            : throw new SizeNotAvailableException(Name, size);

    public bool IsExtraAllowed(string extraId) => _allowedExtraIds.Contains(extraId, StringComparer.Ordinal);

    public void SetAvailability(bool isAvailable) => IsAvailable = isAvailable;
}
