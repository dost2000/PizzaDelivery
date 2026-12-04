using PizzaDelivery.Core.Domain;

namespace PizzaDelivery.Core.Repositories;

public interface IMenuRepository
{
    IReadOnlyList<MenuItem> GetMenuItems();

    IReadOnlyList<Extra> GetExtras();

    /// <summary>Pizzeria branches that cook and deliver orders.</summary>
    IReadOnlyList<Branch> GetBranches();

    MenuItem? FindMenuItem(string id);

    Extra? FindExtra(string id);

    Branch? FindBranch(string id);

    /// <summary>Adds the item or replaces the one with the same Id, then saves.</summary>
    void SaveMenuItem(MenuItem item);

    /// <summary>Adds the extra or replaces the one with the same Id, then saves.</summary>
    void SaveExtra(Extra extra);
}
