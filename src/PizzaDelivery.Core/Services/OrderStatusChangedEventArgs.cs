using PizzaDelivery.Core.Domain;

namespace PizzaDelivery.Core.Services;

public sealed class OrderStatusChangedEventArgs(
    string orderNumber,
    OrderStatus oldStatus,
    OrderStatus newStatus,
    DateTimeOffset changedAt,
    string? reason) : EventArgs
{
    public string OrderNumber { get; } = orderNumber;
    public OrderStatus OldStatus { get; } = oldStatus;
    public OrderStatus NewStatus { get; } = newStatus;
    public DateTimeOffset ChangedAt { get; } = changedAt;
    public string? Reason { get; } = reason;
}
