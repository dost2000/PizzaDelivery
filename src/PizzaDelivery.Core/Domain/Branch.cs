namespace PizzaDelivery.Core.Domain;

/// <summary>A pizzeria branch: the kitchen that cooks the order and the point couriers start from.</summary>
public sealed class Branch
{
    public Branch(string id, string name, string address, GeoPoint location)
    {
        Id = Guard.NotBlank(id, nameof(id));
        Name = Guard.NotBlank(name, nameof(name));
        Address = Guard.NotBlank(address, nameof(address));
        Location = location ?? throw new ArgumentNullException(nameof(location));
    }

    public string Id { get; }
    public string Name { get; }
    public string Address { get; }
    public GeoPoint Location { get; }
}
