using System.Globalization;
using PizzaDelivery.Core.Domain;
using static PizzaDelivery.App.Ui.ConsoleInput;
using static PizzaDelivery.App.Ui.ConsoleOutput;

namespace PizzaDelivery.App.Ui;

internal sealed class InventoryScreen(AppServices services)
{
    public void Show()
    {
        Header("Ингредиент қоры");
        var inventory = services.Inventory.GetInventory();

        Table(
            ["Ингредиент", "Қалдық", "Бірлік", "Брондалған"],
            inventory.Ingredients.Select(i => (IReadOnlyList<string>)
            [
                i.Name,
                Amount(inventory.GetStock(i.Id)),
                i.Unit.ToKazakh(),
                inventory.GetReserved(i.Id) is var reserved and > 0m ? Amount(reserved) : "—",
            ]),
            1, 3);
        Muted("  «Брондалған» — дайындалып жатқан тапсырыстар үшін қордан алынған мөлшер.");

        var unavailable = MenuView.OutOfStockById(services.Inventory);
        if (unavailable.Count > 0)
        {
            Console.WriteLine();
            foreach (var item in services.Menu.GetMenuItems().Where(i => unavailable.ContainsKey(i.Id)))
            {
                Info($"  {item.Name}: {unavailable[item.Id]}");
            }
        }
    }

    public void Restock()
    {
        Header("Қорды толықтыру");
        var inventory = services.Inventory.GetInventory();
        var labels = inventory.Ingredients
            .Select(i => $"{i.Name} — {Amount(inventory.GetStock(i.Id))} {i.Unit.ToKazakh()}")
            .ToList();

        if (ReadChoice("Ингредиент:", labels) is not { } index)
        {
            return;
        }

        var ingredient = inventory.Ingredients[index];
        var amount = ReadDecimal($"Қанша қосу керек ({ingredient.Unit.ToKazakh()})? ", 0.01m, 1_000_000m);

        services.Inventory.Restock(ingredient.Id, amount);
        Success($"{ingredient.Name}: +{Amount(amount)} {ingredient.Unit.ToKazakh()}, " +
                $"қазір {Amount(inventory.GetStock(ingredient.Id))} {ingredient.Unit.ToKazakh()}.");
    }

    private static string Amount(decimal value) => value.ToString("#,0.##", new NumberFormatInfo { NumberGroupSeparator = " " });
}
