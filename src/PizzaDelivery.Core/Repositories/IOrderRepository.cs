using PizzaDelivery.Core.Domain;

namespace PizzaDelivery.Core.Repositories;

public interface IOrderRepository
{
    /// <summary>All orders in the order they were added.</summary>
    IReadOnlyList<Order> GetAll();

    /// <summary>Case-insensitive lookup; null if there is no such order.</summary>
    Order? GetByNumber(string number);

    /// <summary>Stores a new order. Throws if the number already exists.</summary>
    void Add(Order order);

    /// <summary>Saves changes of an existing order. Throws if the number is unknown.</summary>
    void Update(Order order);
}
