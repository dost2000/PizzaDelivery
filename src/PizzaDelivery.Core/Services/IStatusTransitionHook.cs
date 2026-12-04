using PizzaDelivery.Core.Domain;

namespace PizzaDelivery.Core.Services;

/// <summary>
/// Extension point of OrderStatusService. Called after the transition has been validated
/// and before the status is changed. Throwing an exception cancels the transition:
/// the status, history and StatusChanged event stay untouched.
/// </summary>
/// <remarks>
/// Unlike the StatusChanged event (raised after the change), a hook can veto a transition,
/// e.g. a rule like "the kitchen is closed → no Preparing" (tests use it this way).
/// </remarks>
public interface IStatusTransitionHook
{
    void OnTransitioning(Order order, OrderStatus from, OrderStatus to);
}
