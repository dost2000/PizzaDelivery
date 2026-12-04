using PizzaDelivery.Infrastructure;
using PizzaDelivery.Core.Domain;
using PizzaDelivery.Core.Services;
using static PizzaDelivery.App.Ui.ConsoleOutput;

namespace PizzaDelivery.App.Ui;

internal sealed class MenuView(AppServices services)
{
    public void Show()
    {
        Header("Мәзір");

        foreach (var category in services.Menu.GetMenuItems().GroupBy(i => i.Category))
        {
            Console.WriteLine($"{category.Key}:");
            foreach (var item in category)
            {
                var prices = string.Join("  |  ", item.Prices
                    .OrderBy(p => p.Key)
                    .Select(p => $"{p.Key.ToKazakh()} {Money(p.Value)} ({DisplayFormat.Grams(item.GetWeightGrams(p.Key))})"));
                var text = $"  {item.Name,-18} {prices}";

                if (!item.IsAvailable)
                {
                    Muted(text + "  [стоп-лист]");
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
        Console.WriteLine("Филиалдар (жеткізу ең жақын филиалдан):");
        foreach (var branch in services.Menu.GetBranches())
        {
            Console.WriteLine($"  {branch.Name,-10} {branch.Address}");
        }

        Console.WriteLine();
        Console.WriteLine($"Жеткізу: {DescribeTariff(services.Delivery.Tariff)}");
    }

    public static string DescribeTariff(DeliveryTariff t)
    {
        var free = t.FreeDeliveryFrom is { } threshold ? $", {Money(threshold)} бастап тегін" : string.Empty;
        return $"{Money(t.BaseFee)} + {Money(t.FeePerKm)}/км{free}, ең көбі {DisplayFormat.Km(t.MaxDistanceKm)}";
    }

    /// <summary>"Сайран филиалы → 4,2 км, 1 150 ₸, ~35 мин".</summary>
    public static string Describe(DeliveryQuote q) =>
        $"{q.Branch.Name} филиалы → {DisplayFormat.Km(q.DistanceKm)}, {Money(q.Fee)}, ~{q.EstimatedMinutes} мин";
}
