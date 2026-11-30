using PizzaDelivery.Core.Exceptions;

namespace PizzaDelivery.Core.Domain;

/// <summary>
/// Ingredient stock plus reservations made for orders in Preparing.
/// A reservation remembers exactly what was taken, so a cancel returns the same amounts
/// even if the recipe changed in the meantime.
/// </summary>
public sealed class Inventory
{
    private readonly List<Ingredient> _ingredientList = [];
    private readonly Dictionary<string, Ingredient> _ingredients = new(StringComparer.Ordinal);
    private readonly Dictionary<string, decimal> _stock = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Dictionary<string, decimal>> _reservations = new(StringComparer.OrdinalIgnoreCase);

    public Inventory(
        IEnumerable<Ingredient> ingredients,
        IReadOnlyDictionary<string, decimal> stock,
        IReadOnlyDictionary<string, IReadOnlyDictionary<string, decimal>>? reservations = null)
    {
        ArgumentNullException.ThrowIfNull(ingredients);
        ArgumentNullException.ThrowIfNull(stock);

        foreach (var ingredient in ingredients)
        {
            ArgumentNullException.ThrowIfNull(ingredient, nameof(ingredients));
            if (!_ingredients.TryAdd(ingredient.Id, ingredient))
            {
                throw new ArgumentException($"«{ingredient.Id}» ингредиенті екі рет көрсетілген.", nameof(ingredients));
            }

            _ingredientList.Add(ingredient);
            _stock[ingredient.Id] = 0m;
        }

        foreach (var (id, amount) in stock)
        {
            if (!_ingredients.ContainsKey(id))
            {
                throw new ArgumentException($"Белгісіз ингредиент: «{id}».", nameof(stock));
            }

            _stock[id] = Guard.NonNegativeAmount(amount, nameof(stock));
        }

        foreach (var (orderNumber, amounts) in reservations ?? new Dictionary<string, IReadOnlyDictionary<string, decimal>>())
        {
            _reservations[Guard.NotBlank(orderNumber, nameof(reservations))] = amounts.ToDictionary(
                a => Guard.NotBlank(a.Key, nameof(reservations)),
                a => Guard.Positive(a.Value, nameof(reservations)),
                StringComparer.Ordinal);
        }

        Ingredients = _ingredientList.AsReadOnly();
    }

    public IReadOnlyList<Ingredient> Ingredients { get; }

    public IReadOnlyDictionary<string, IReadOnlyDictionary<string, decimal>> Reservations =>
        _reservations.ToDictionary(
            r => r.Key,
            r => (IReadOnlyDictionary<string, decimal>)r.Value.AsReadOnly(),
            StringComparer.OrdinalIgnoreCase).AsReadOnly();

    public Ingredient? FindIngredient(string id) => _ingredients.GetValueOrDefault(id);

    /// <summary>Stock left; unknown ingredients count as 0.</summary>
    public decimal GetStock(string ingredientId) => _stock.GetValueOrDefault(ingredientId);

    /// <summary>Total amount currently held by reservations (already taken out of stock).</summary>
    public decimal GetReserved(string ingredientId) => _reservations.Values.Sum(r => r.GetValueOrDefault(ingredientId));

    public bool HasReservation(string orderNumber) => _reservations.ContainsKey(orderNumber);

    /// <summary>Ingredients whose stock is below the requirement. Empty list = everything is enough.</summary>
    public IReadOnlyList<IngredientShortage> FindShortages(IReadOnlyDictionary<string, decimal> required)
    {
        ArgumentNullException.ThrowIfNull(required);
        return required
            .Where(r => r.Value > GetStock(r.Key))
            .Select(r =>
            {
                var ingredient = FindIngredient(r.Key);
                return new IngredientShortage(
                    r.Key, ingredient?.Name ?? r.Key, ingredient?.Unit ?? IngredientUnit.Gram, r.Value, GetStock(r.Key));
            })
            .OrderBy(s => s.Name, StringComparer.Ordinal)
            .ToList()
            .AsReadOnly();
    }

    public void Restock(string ingredientId, decimal amount)
    {
        if (!_ingredients.ContainsKey(ingredientId))
        {
            throw new ArgumentException($"Белгісіз ингредиент: «{ingredientId}».", nameof(ingredientId));
        }

        _stock[ingredientId] += Guard.Positive(amount, nameof(amount));
    }

    /// <summary>
    /// All-or-nothing: if anything is short, nothing is taken (OutOfStockException).
    /// Returns false if this order already has a reservation (nothing is taken twice).
    /// </summary>
    internal bool Reserve(string orderNumber, IReadOnlyDictionary<string, decimal> required)
    {
        if (HasReservation(orderNumber))
        {
            return false;
        }

        var shortages = FindShortages(required);
        if (shortages.Count > 0)
        {
            throw new OutOfStockException(shortages);
        }

        var taken = required.Where(r => r.Value > 0m).ToDictionary(r => r.Key, r => r.Value, StringComparer.Ordinal);
        foreach (var (id, amount) in taken)
        {
            _stock[id] -= amount;
        }

        _reservations[orderNumber] = taken;
        return true;
    }

    /// <summary>Puts the reserved amounts back into stock. Returns the amounts, or null if there was no reservation.</summary>
    internal IReadOnlyDictionary<string, decimal>? Release(string orderNumber)
    {
        if (!_reservations.Remove(orderNumber, out var taken))
        {
            return null;
        }

        foreach (var (id, amount) in taken)
        {
            _stock[id] = _stock.GetValueOrDefault(id) + amount;
        }

        return taken.AsReadOnly();
    }

    /// <summary>The ingredients were used for real (order left the kitchen): forget the reservation.</summary>
    internal IReadOnlyDictionary<string, decimal>? Complete(string orderNumber) =>
        _reservations.Remove(orderNumber, out var taken) ? taken.AsReadOnly() : null;

    /// <summary>Undo helper for a failed save: restores a reservation without touching stock.</summary>
    internal void RestoreReservation(string orderNumber, IReadOnlyDictionary<string, decimal> taken) =>
        _reservations[orderNumber] = taken.ToDictionary(t => t.Key, t => t.Value, StringComparer.Ordinal);

    /// <summary>Undo helper for a failed save.</summary>
    internal void TakeBack(string ingredientId, decimal amount) => _stock[ingredientId] -= amount;
}
