namespace PizzaDelivery.Core.Exceptions;

public sealed class EmptyOrderException(string orderNumber)
    : DomainException($"{orderNumber} тапсырысы бос: бос тапсырысты растауға болмайды.")
{
    public string OrderNumber { get; } = orderNumber;
}
