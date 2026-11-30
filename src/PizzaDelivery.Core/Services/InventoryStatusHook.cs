using PizzaDelivery.Core.Domain;

namespace PizzaDelivery.Core.Services;

/// <summary>
/// Connects stock to order statuses:
/// New → Preparing: reserve (veto with OutOfStockException if short);
/// Preparing → Cancelled: release; Preparing → OnTheWay: the reservation is used up.
/// </summary>
public sealed class InventoryStatusHook(InventoryService inventory) : IStatusTransitionHook
{
    private readonly InventoryService _inventory = inventory ?? throw new ArgumentNullException(nameof(inventory));

    public void OnTransitioning(Order order, OrderStatus from, OrderStatus to)
    {
        switch (from, to)
        {
            case (OrderStatus.New, OrderStatus.Preparing):
                _inventory.Reserve(order);
                break;
            case (OrderStatus.Preparing, OrderStatus.Cancelled):
                _inventory.Release(order);
                break;
            case (OrderStatus.Preparing, OrderStatus.OnTheWay):
                _inventory.Complete(order);
                break;
        }
    }
}
