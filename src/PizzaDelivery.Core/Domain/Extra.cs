namespace PizzaDelivery.Core.Domain;

/// <summary>A topping or add-on that can be added to a menu item (cheese, bacon, sauce…).</summary>
public sealed class Extra
{
    public Extra(string id, string name, decimal price)
    {
        Id = Guard.NotBlank(id, nameof(id));
        Name = Guard.NotBlank(name, nameof(name));
        Price = Guard.NonNegativePrice(price, nameof(price));
    }

    public string Id { get; }
    public string Name { get; }
    public decimal Price { get; }
}
