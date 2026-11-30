namespace PizzaDelivery.Core.Exceptions;

/// <summary>The menu item is on the stop list (IsAvailable == false).</summary>
public sealed class MenuItemUnavailableException(string itemName)
    : DomainException($"«{itemName}» қазір қолжетімсіз (стоп-листте).")
{
    public string ItemName { get; } = itemName;
}

/// <summary>The extra is not in the menu item's AllowedExtraIds.</summary>
public sealed class ExtraNotAllowedException(string itemName, string extraName)
    : DomainException($"«{extraName}» қоспасын «{itemName}» позициясына қосуға болмайды.")
{
    public string ItemName { get; } = itemName;
    public string ExtraName { get; } = extraName;
}

public sealed class OrderLineNotFoundException(string orderNumber, Guid lineId)
    : DomainException($"{orderNumber} тапсырысында мұндай позиция жоқ (Id: {lineId}).")
{
    public string OrderNumber { get; } = orderNumber;
    public Guid LineId { get; } = lineId;
}
