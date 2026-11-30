using PizzaDelivery.Core.Domain;
using PizzaDelivery.Core.Repositories;

namespace PizzaDelivery.Core.Services;

public sealed record UnavailableMenuItem(MenuItem Item, PizzaSize CheckedSize, IReadOnlyList<IngredientShortage> Shortages);

public sealed class InventoryService(IInventoryRepository inventory, IMenuRepository menu)
{
    private readonly IInventoryRepository _inventory = inventory ?? throw new ArgumentNullException(nameof(inventory));
    private readonly IMenuRepository _menu = menu ?? throw new ArgumentNullException(nameof(menu));

    public Inventory GetInventory() => _inventory.Get();

    /// <summary>Ingredients for <paramref name="quantity"/> items: recipe × size factor, plus extras (not scaled).</summary>
    public IReadOnlyDictionary<string, decimal> CalculateRequirement(
        MenuItem item, PizzaSize size, IEnumerable<Extra> extras, int quantity)
    {
        ArgumentNullException.ThrowIfNull(item);
        ArgumentNullException.ThrowIfNull(extras);
        if (quantity <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(quantity), quantity, OrderLine.QuantityMustBePositiveMessage);
        }

        var total = new Dictionary<string, decimal>(StringComparer.Ordinal);
        AddTo(total, item.GetIngredients(size), quantity);
        foreach (var extra in extras)
        {
            AddTo(total, extra.Ingredients, quantity);
        }

        return total.AsReadOnly();
    }

    /// <summary>Ingredients for the whole order, using the current menu recipes.</summary>
    public IReadOnlyDictionary<string, decimal> CalculateRequirement(Order order)
    {
        ArgumentNullException.ThrowIfNull(order);

        var total = new Dictionary<string, decimal>(StringComparer.Ordinal);
        foreach (var line in order.Lines)
        {
            var item = _menu.FindMenuItem(line.MenuItemId)
                       ?? throw new InvalidOperationException(
                           $"«{line.ItemNameSnapshot}» мәзірде жоқ: ингредиенттерін есептеу мүмкін емес.");
            var extras = line.Extras
                .Select(e => _menu.FindExtra(e.ExtraId)
                             ?? throw new InvalidOperationException(
                                 $"«{e.Name}» қоспасы мәзірде жоқ: ингредиенттерін есептеу мүмкін емес."))
                .ToList();

            AddTo(total, CalculateRequirement(item, line.Size, extras, line.Quantity), 1);
        }

        return total.AsReadOnly();
    }

    /// <summary>What is missing to make this line now. Empty list = enough stock.</summary>
    public IReadOnlyList<IngredientShortage> CheckAvailability(
        MenuItem item, PizzaSize size, IEnumerable<Extra> extras, int quantity) =>
        _inventory.Get().FindShortages(CalculateRequirement(item, size, extras, quantity));

    /// <summary>What is missing to prepare the whole order now.</summary>
    public IReadOnlyList<IngredientShortage> CheckAvailability(Order order) =>
        _inventory.Get().FindShortages(CalculateRequirement(order));

    /// <summary>Items that cannot be made even in their smallest size with the current stock.</summary>
    public IReadOnlyList<UnavailableMenuItem> GetUnavailableMenuItems()
    {
        var stock = _inventory.Get();
        return _menu.GetMenuItems()
            .Select(item =>
            {
                var smallest = item.Prices.Keys.Min();
                return new UnavailableMenuItem(item, smallest, stock.FindShortages(item.GetIngredients(smallest)));
            })
            .Where(u => u.Shortages.Count > 0)
            .ToList()
            .AsReadOnly();
    }

    /// <summary>Takes the order's ingredients out of stock (New → Preparing). OutOfStockException if short.</summary>
    public void Reserve(Order order)
    {
        ArgumentNullException.ThrowIfNull(order);
        var stock = _inventory.Get();
        if (!stock.Reserve(order.Number, CalculateRequirement(order)))
        {
            return; // already reserved earlier
        }

        SaveOrUndo(stock, () => stock.Release(order.Number));
    }

    /// <summary>Returns the reserved ingredients to stock (Preparing → Cancelled).</summary>
    public void Release(Order order)
    {
        ArgumentNullException.ThrowIfNull(order);
        var stock = _inventory.Get();
        if (stock.Release(order.Number) is not { } returned)
        {
            return;
        }

        SaveOrUndo(stock, () => stock.Reserve(order.Number, returned));
    }

    /// <summary>The order left the kitchen: ingredients are used for good, the reservation is dropped.</summary>
    public void Complete(Order order)
    {
        ArgumentNullException.ThrowIfNull(order);
        var stock = _inventory.Get();
        if (stock.Complete(order.Number) is not { } taken)
        {
            return;
        }

        SaveOrUndo(stock, () => stock.RestoreReservation(order.Number, taken));
    }

    public void Restock(string ingredientId, decimal amount)
    {
        var stock = _inventory.Get();
        stock.Restock(ingredientId, amount);
        SaveOrUndo(stock, () => stock.TakeBack(ingredientId, amount));
    }

    /// <summary>Keeps memory and file in sync: if saving fails, the in-memory change is undone.</summary>
    private void SaveOrUndo(Inventory stock, Action undo)
    {
        try
        {
            _inventory.Save(stock);
        }
        catch
        {
            undo();
            throw;
        }
    }

    private static void AddTo(Dictionary<string, decimal> total, IReadOnlyDictionary<string, decimal> part, int times)
    {
        foreach (var (id, amount) in part)
        {
            total[id] = total.GetValueOrDefault(id) + amount * times;
        }
    }
}
