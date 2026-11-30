using PizzaDelivery.Core.Domain;

namespace PizzaDelivery.Core.Exceptions;

public sealed class InvalidStatusTransitionException(OrderStatus from, OrderStatus to)
    : DomainException($"«{from.ToKazakh()}» күйінен «{to.ToKazakh()}» күйіне ауысуға болмайды")
{
    public OrderStatus From { get; } = from;
    public OrderStatus To { get; } = to;
}
