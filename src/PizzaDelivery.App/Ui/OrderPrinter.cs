using PizzaDelivery.Core.Domain;
using PizzaDelivery.Core.Services;
using static PizzaDelivery.App.Ui.ConsoleOutput;

namespace PizzaDelivery.App.Ui;

internal static class OrderPrinter
{
    public static void PrintCart(Order order)
    {
        if (order.Lines.Count == 0)
        {
            Muted("  Себет бос.");
            return;
        }

        for (var i = 0; i < order.Lines.Count; i++)
        {
            var line = order.Lines[i];
            var perItem = line.UnitPriceSnapshot + line.Extras.Sum(e => e.Price);
            Console.WriteLine(
                $"  {i + 1}. {line.ItemNameSnapshot} ({line.Size.ToKazakh()}) — {Money(perItem)} × {line.Quantity} = {Money(line.LineTotal)}");
            foreach (var extra in line.Extras)
            {
                Muted($"       + {extra.Name} ({Money(extra.Price)})");
            }
        }
    }

    public static void PrintBill(Order order, OrderPriceBreakdown price)
    {
        Row("Позициялар сомасы", Money(price.Subtotal));
        if (order.AppliedDiscountCode is { } code)
        {
            Row($"Жеңілдік ({code})", price.Discount > 0 ? "−" + Money(price.Discount) : "0 ₸ (шарт орындалмады)");
        }

        var delivery = order.ZoneSnapshot.Route is { } route
            ? $"{order.ZoneSnapshot.Name}, {PizzaDelivery.Infrastructure.DisplayFormat.Km(route.DistanceKm)}"
            : order.ZoneSnapshot.Name;
        Row($"Жеткізу ({delivery})",
            price.DeliveryFee == 0m && order.Lines.Count > 0 ? "тегін" : Money(price.DeliveryFee));
        Console.WriteLine("  " + new string('─', 42));
        Row("БАРЛЫҒЫ", Money(price.Total));
    }

    public static void PrintDetails(Order order, PricingService pricing)
    {
        Console.WriteLine($"  Тапсырыс:  {order.Number}  [{order.Status.ToKazakh()}]");
        Console.WriteLine($"  Уақыты:    {order.CreatedAt.ToLocalTime():dd.MM.yyyy HH:mm}");
        Console.WriteLine($"  Клиент:    {order.CustomerName}, {order.Phone}");
        Console.WriteLine($"  Мекенжай:  {order.AddressSnapshot}");
        Console.WriteLine();
        PrintCart(order);
        Console.WriteLine();
        PrintBill(order, pricing.Calculate(order));
    }

    public static void PrintTable(IReadOnlyList<Order> orders, PricingService pricing)
    {
        Table(
            ["№", "Нөмір", "Уақыт", "Клиент", "Күй", "Сома"],
            orders.Select((o, i) => (IReadOnlyList<string>)
            [
                (i + 1).ToString(),
                o.Number,
                o.CreatedAt.ToLocalTime().ToString("dd.MM HH:mm"),
                o.CustomerName,
                o.Status.ToKazakh(),
                Money(pricing.Calculate(o).Total),
            ]),
            0, 5);
    }

    public static void PrintHistory(Order order)
    {
        Console.WriteLine($"  {order.Number} — {order.CustomerName}");
        Table(
            ["Уақыт", "Күй", "Себеп"],
            order.History.Select(h => (IReadOnlyList<string>)
            [
                h.ChangedAt.ToLocalTime().ToString("dd.MM.yyyy HH:mm"),
                h.Status.ToKazakh(),
                h.Reason ?? "—",
            ]));
    }

    private static void Row(string label, string value) => Console.WriteLine($"  {label,-28}{value,14}");
}
