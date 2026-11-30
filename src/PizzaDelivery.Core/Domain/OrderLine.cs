namespace PizzaDelivery.Core.Domain;

/// <summary>
/// One order position. Holds no reference to the menu: name, price and extras are snapshots,
/// so later menu changes never affect an existing order.
/// Mutators are internal: a line is changed only through its owning <see cref="Order"/>,
/// which enforces the "editable only in New" rule.
/// </summary>
public sealed class OrderLine
{
    public const string QuantityMustBePositiveMessage = "Саны 0-ден үлкен болуы тиіс.";

    private readonly List<ExtraSnapshot> _extras = [];

    internal OrderLine(
        Guid id,
        string menuItemId,
        string itemNameSnapshot,
        PizzaSize size,
        decimal unitPriceSnapshot,
        IEnumerable<ExtraSnapshot> extras,
        int quantity)
    {
        if (id == Guid.Empty)
        {
            throw new ArgumentException("Позиция идентификаторы бос болмауы тиіс.", nameof(id));
        }

        if (!Enum.IsDefined(size))
        {
            throw new ArgumentOutOfRangeException(nameof(size), size, "Белгісіз пицца өлшемі.");
        }

        Id = id;
        MenuItemId = Guard.NotBlank(menuItemId, nameof(menuItemId));
        ItemNameSnapshot = Guard.NotBlank(itemNameSnapshot, nameof(itemNameSnapshot));
        Size = size;
        UnitPriceSnapshot = Guard.NonNegativePrice(unitPriceSnapshot, nameof(unitPriceSnapshot));
        Extras = _extras.AsReadOnly();
        ReplaceExtras(extras);
        Quantity = EnsurePositive(quantity);
    }

    public Guid Id { get; }
    public string MenuItemId { get; }
    public string ItemNameSnapshot { get; }
    public PizzaSize Size { get; }
    public decimal UnitPriceSnapshot { get; }
    public IReadOnlyList<ExtraSnapshot> Extras { get; }
    public int Quantity { get; private set; }

    public decimal LineTotal => (UnitPriceSnapshot + _extras.Sum(e => e.Price)) * Quantity;

    /// <summary>Rehydrates a line from storage. All constructor checks still apply.</summary>
    public static OrderLine Restore(
        Guid id,
        string menuItemId,
        string itemNameSnapshot,
        PizzaSize size,
        decimal unitPriceSnapshot,
        IEnumerable<ExtraSnapshot> extras,
        int quantity) =>
        new(id, menuItemId, itemNameSnapshot, size, unitPriceSnapshot, extras, quantity);

    public bool HasExtra(string extraId) => _extras.Exists(e => e.ExtraId == extraId);

    internal void ChangeQuantity(int quantity) => Quantity = EnsurePositive(quantity);

    internal void AddExtra(ExtraSnapshot extra)
    {
        ArgumentNullException.ThrowIfNull(extra);
        if (HasExtra(extra.ExtraId))
        {
            throw new ArgumentException($"«{extra.Name}» қоспасы бұл позицияда бар.", nameof(extra));
        }

        _extras.Add(extra);
    }

    /// <returns>False if the line had no such extra.</returns>
    internal bool RemoveExtra(string extraId) => _extras.RemoveAll(e => e.ExtraId == extraId) > 0;

    /// <summary>Replaces all extras at once; validates everything before changing anything.</summary>
    internal void ReplaceExtras(IEnumerable<ExtraSnapshot> extras)
    {
        ArgumentNullException.ThrowIfNull(extras);
        var list = extras.ToList();

        if (list.Exists(e => e is null))
        {
            throw new ArgumentException("Қоспалар тізімінде бос элемент бар.", nameof(extras));
        }

        if (list.Select(e => e.ExtraId).Distinct(StringComparer.Ordinal).Count() != list.Count)
        {
            throw new ArgumentException("Бір қоспаны позицияға екі рет қосуға болмайды.", nameof(extras));
        }

        _extras.Clear();
        _extras.AddRange(list);
    }

    private static int EnsurePositive(int quantity) =>
        quantity > 0
            ? quantity
            : throw new ArgumentOutOfRangeException(nameof(quantity), quantity, QuantityMustBePositiveMessage);
}
