using PizzaDelivery.Core.Domain;
using PizzaDelivery.Core.Exceptions;

namespace PizzaDelivery.Core.Services;

/// <summary>
/// The only place where an order's status is changed. Knows nothing about stock or storage:
/// extra behaviour is plugged in through <see cref="IStatusTransitionHook"/> (before, can veto)
/// and the <see cref="StatusChanged"/> event (after).
/// </summary>
public sealed class OrderStatusService
{
    private static readonly Dictionary<OrderStatus, OrderStatus[]> AllowedTransitions = new()
    {
        [OrderStatus.New] = [OrderStatus.Preparing, OrderStatus.Cancelled],
        [OrderStatus.Preparing] = [OrderStatus.OnTheWay, OrderStatus.Cancelled],
        [OrderStatus.OnTheWay] = [OrderStatus.Delivered],
        [OrderStatus.Delivered] = [],
        [OrderStatus.Cancelled] = [],
    };

    private readonly TimeProvider _timeProvider;
    private readonly IReadOnlyList<IStatusTransitionHook> _hooks;

    public OrderStatusService(TimeProvider? timeProvider = null, IEnumerable<IStatusTransitionHook>? hooks = null)
    {
        _timeProvider = timeProvider ?? TimeProvider.System;
        _hooks = (hooks ?? []).ToList().AsReadOnly();
    }

    /// <summary>Raised after the status has changed and the history entry has been written.</summary>
    public event EventHandler<OrderStatusChangedEventArgs>? StatusChanged;

    public bool CanTransition(OrderStatus from, OrderStatus to) =>
        AllowedTransitions.TryGetValue(from, out var targets) && Array.IndexOf(targets, to) >= 0;

    public IReadOnlyList<OrderStatus> GetAllowedNext(OrderStatus status) =>
        AllowedTransitions.TryGetValue(status, out var targets)
            ? Array.AsReadOnly(targets) // wrapper, so callers cannot modify the static array
            : [];

    public void ChangeStatus(Order order, OrderStatus newStatus, string? reason = null)
    {
        ArgumentNullException.ThrowIfNull(order);

        var oldStatus = order.Status;
        if (!CanTransition(oldStatus, newStatus))
        {
            throw new InvalidStatusTransitionException(oldStatus, newStatus);
        }

        if (oldStatus == OrderStatus.New && newStatus == OrderStatus.Preparing)
        {
            order.EnsureCanBeConfirmed();
        }

        foreach (var hook in _hooks)
        {
            hook.OnTransitioning(order, oldStatus, newStatus); // may throw → no transition
        }

        var changedAt = _timeProvider.GetUtcNow();
        order.SetStatus(newStatus, reason, changedAt);

        var entry = order.History[^1];
        StatusChanged?.Invoke(this, new OrderStatusChangedEventArgs(
            order.Number, oldStatus, newStatus, entry.ChangedAt, entry.Reason));
    }
}
