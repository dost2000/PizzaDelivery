using PizzaDelivery.Core.Domain;

namespace PizzaDelivery.Core.Exceptions;

/// <summary>Thrown by <see cref="MenuItem.GetPrice"/> when the item has no price for the requested size.</summary>
public sealed class SizeNotAvailableException(string itemName, PizzaSize size)
    : DomainException($"«{itemName}» «{size.ToKazakh()}» өлшемінде дайындалмайды.")
{
    public string ItemName { get; } = itemName;
    public PizzaSize Size { get; } = size;
}
