using PizzaDelivery.Core.Domain;

namespace PizzaDelivery.Core.Exceptions;

/// <summary>Thrown when the order's contents are changed outside the New status.</summary>
public sealed class OrderLockedException(OrderStatus status)
    : DomainException(
        $"Тапсырыс құрамын тек «{OrderStatus.New.ToKazakh()}» күйінде өзгертуге болады. " +
        $"Қазіргі күйі: «{status.ToKazakh()}».")
{
    public OrderStatus Status { get; } = status;
}
