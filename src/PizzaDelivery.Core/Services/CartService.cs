using PizzaDelivery.Core.Domain;
using PizzaDelivery.Core.Exceptions;

namespace PizzaDelivery.Core.Services;

/// <summary>
/// Turns menu data into order lines. This is the only place that knows both the menu and the order:
/// it checks availability and allowed extras, then copies current menu prices into snapshots.
/// </summary>
public sealed class CartService
{
    public OrderLine CreateLine(MenuItem item, PizzaSize size, IEnumerable<Extra> extras, int quantity)
    {
        ArgumentNullException.ThrowIfNull(extras);
        EnsureCanOrder(item);

        var unitPrice = item.GetPrice(size); // SizeNotAvailableException if the size is not offered
        var extraSnapshots = CreateExtraSnapshots(item, extras);

        return new OrderLine(Guid.NewGuid(), item.Id, item.Name, size, unitPrice, extraSnapshots, quantity);
    }

    /// <summary>Throws MenuItemUnavailableException if the item is on the stop list.</summary>
    public void EnsureCanOrder(MenuItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        if (!item.IsAvailable)
        {
            throw new MenuItemUnavailableException(item.Name);
        }
    }

    /// <summary>Changes a line's extras, checking them against the line's menu item.</summary>
    public void ChangeLineExtras(Order order, Guid lineId, MenuItem item, IEnumerable<Extra> extras)
    {
        ArgumentNullException.ThrowIfNull(order);
        ArgumentNullException.ThrowIfNull(item);

        var line = order.GetLine(lineId);
        if (line.MenuItemId != item.Id)
        {
            throw new ArgumentException("Мәзір позициясы тапсырыс позициясына сәйкес келмейді.", nameof(item));
        }

        order.ChangeLineExtras(lineId, CreateExtraSnapshots(item, extras));
    }

    public IReadOnlyList<ExtraSnapshot> CreateExtraSnapshots(MenuItem item, IEnumerable<Extra> extras)
    {
        ArgumentNullException.ThrowIfNull(item);
        ArgumentNullException.ThrowIfNull(extras);

        var snapshots = new List<ExtraSnapshot>();
        foreach (var extra in extras)
        {
            ArgumentNullException.ThrowIfNull(extra, nameof(extras));
            if (!item.IsExtraAllowed(extra.Id))
            {
                throw new ExtraNotAllowedException(item.Name, extra.Name);
            }

            snapshots.Add(ExtraSnapshot.From(extra));
        }

        return snapshots.AsReadOnly();
    }
}
