using PizzaDelivery.Core.Domain;

namespace PizzaDelivery.Core.Repositories;

public interface IInventoryRepository
{
    /// <summary>The current inventory (the same instance on every call).</summary>
    Inventory Get();

    void Save(Inventory inventory);
}
