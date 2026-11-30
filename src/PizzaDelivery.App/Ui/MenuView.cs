using PizzaDelivery.Core.Domain;
using PizzaDelivery.Core.Services;
using static PizzaDelivery.App.Ui.ConsoleOutput;

namespace PizzaDelivery.App.Ui;

internal sealed class MenuView(AppServices services)
{
    public void Show()
    {
        Header("Мәзір");
        var outOfStock = OutOfStockById(services.Inventory);

        foreach (var category in services.Menu.GetMenuItems().GroupBy(i => i.Category))
        {
            Console.WriteLine($"{category.Key}:");
            foreach (var item in category)
            {
                var prices = string.Join("  |  ", item.Prices
                    .OrderBy(p => p.Key)
                    .Select(p => $"{p.Key.ToKazakh()} {Money(p.Value)}"));
                var text = $"  {item.Name,-18} {prices}";

                if (!item.IsAvailable)
                {
                    Muted(text + "  [стоп-лист]");
                }
                else if (outOfStock.TryGetValue(item.Id, out var warning))
                {
                    Muted(text);
                    Info("     " + warning);
                }
                else
                {
                    Console.WriteLine(text);
                }
            }
        }

        Console.WriteLine();
        Console.WriteLine("Қоспалар:");
        foreach (var extra in services.Menu.GetExtras())
        {
            Console.WriteLine($"  {extra.Name,-20}{Money(extra.Price),10}");
        }

        Console.WriteLine();
        Console.WriteLine("Жеткізу аймақтары:");
        foreach (var zone in services.Menu.GetZones())
        {
            Console.WriteLine($"  {Describe(zone)}");
        }
    }

    public static string Describe(DeliveryZone zone)
    {
        var free = zone.FreeDeliveryThreshold is { } threshold ? $"{Money(threshold)} бастап тегін" : "тегін жеткізу жоқ";
        return $"{zone.Name} — {Money(zone.Fee)}, {free}, ~{zone.EstimatedMinutes} мин";
    }

    /// <summary>Menu item id → "⚠ Қолжетімсіз: ірімшік жетпейді" for items that cannot be made even in Small.</summary>
    public static IReadOnlyDictionary<string, string> OutOfStockById(InventoryService inventory) =>
        inventory.GetUnavailableMenuItems().ToDictionary(
            u => u.Item.Id,
            u => $"⚠ Қолжетімсіз: {string.Join(", ", u.Shortages.Select(s => s.Name))} жетпейді").AsReadOnly();

    public static string DescribeShortages(IEnumerable<IngredientShortage> shortages) =>
        string.Join(", ", shortages.Select(s => s.Describe()));
}
