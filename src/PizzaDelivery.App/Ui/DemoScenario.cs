using PizzaDelivery.Infrastructure;
using PizzaDelivery.Infrastructure.Persistence;
using PizzaDelivery.Core.Domain;
using PizzaDelivery.Core.Exceptions;
using static PizzaDelivery.App.Ui.ConsoleOutput;

namespace PizzaDelivery.App.Ui;

/// <summary>
/// Step-by-step walkthrough of the main business rules (Enter between steps).
/// Runs on its own temporary data folder, so the operator's data/ is never touched.
/// </summary>
internal sealed class DemoScenario
{
    public void Run()
    {
        var directory = Path.Combine(Path.GetTempPath(), "PizzaDeliveryDemo", Guid.NewGuid().ToString("N"));
        Header("Демо-сценарий");
        Muted($"Демо уақытша деректермен жұмыс істейді ({directory}).");
        Muted("Сіздің data/ папкаңыздағы мәзір мен тапсырыстар өзгермейді.");

        try
        {
            using var services = AppServices.Create(directory); // auto-saving is on until disposed
            using var log = new StatusChangeLog(services.Status);
            Play(services, directory);
        }
        finally
        {
            try
            {
                Directory.Delete(directory, recursive: true);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // Temporary folder; leaving it behind is harmless.
            }
        }
    }

    private static void Play(AppServices s, string directory)
    {
        var pepperoni = Require(s.Menu.FindMenuItem("pepperoni"), "Пепперони");
        var margherita = Require(s.Menu.FindMenuItem("margherita"), "Маргарита");
        var cheese = Require(s.Menu.FindExtra("extra-cheese"), "Қосымша ірімшік");
        var delivery = s.Delivery.Quote(AlmatyDistricts.Find("almaly")!.Center);

        // а) Build the order
        Step("а", "Тапсырыс жинау: Үлкен Пепперони + қосымша ірімшік ×2, Орта Маргарита ×1");
        var order = new Order(
            s.Numbers.Next(), s.Clock.GetUtcNow(), "Демо клиент", "+77000000000", "Абай даңғылы, 1",
            delivery.ToSnapshot());
        var pepperoniLine = s.Cart.CreateLine(pepperoni, PizzaSize.Large, [cheese], 2);
        order.AddLine(pepperoniLine);
        order.AddLine(s.Cart.CreateLine(margherita, PizzaSize.Medium, [], 1));
        Console.WriteLine($"  Тапсырыс {order.Number}, Алмалы ауданы → {MenuView.Describe(delivery)}");
        OrderPrinter.PrintCart(order);
        Pause();

        // б) Promo code, then a second attempt
        Step("б", "PIZZA10 промокоды және оны екінші рет қолдану");
        s.Discounts.ApplyCode(order, "PIZZA10");
        Success($"  PIZZA10 қолданылды: −{Money(s.Pricing.Calculate(order).Discount)} (позициялардың 10%-ы)");
        Console.WriteLine("  Енді кодты тағы бір рет енгізіп көреміз:");
        ExpectRejection(() => s.Discounts.ApplyCode(order, "PIZZA10"));
        Pause();

        // в) Quantity 0
        Step("в", "Пепперони санын 0-ге өзгерту");
        ExpectRejection(() => order.ChangeLineQuantity(pepperoniLine.Id, 0));
        Console.WriteLine($"  Саны өзгерген жоқ: {pepperoniLine.Quantity}");
        Pause();

        // г) Bill, then confirm
        Step("г", "Есепшот");
        OrderPrinter.PrintBill(order, s.Pricing.Calculate(order));
        s.Orders.Add(order);
        Success($"  {order.Number} расталып, orders.json файлына сақталды.");
        Pause();

        // д) Menu price change does not affect the order
        Step("д", "Мәзірде Пепперони бағасын өзгерту (+1 000 ₸ әр өлшемге)");
        var totalBefore = s.Pricing.Calculate(order).Total;
        s.Menu.SaveMenuItem(new MenuItem(
            pepperoni.Id, pepperoni.Name, pepperoni.Category,
            pepperoni.Prices.ToDictionary(p => p.Key, p => p.Value + 1000m),
            pepperoni.AllowedExtraIds, pepperoni.Recipe, pepperoni.IsAvailable));
        var newPrice = s.Menu.FindMenuItem("pepperoni")!.GetPrice(PizzaSize.Large);

        // Read the order back from the file to show the snapshot survived saving too.
        var reloaded = new JsonOrderRepository(Path.Combine(directory, "orders.json")).GetByNumber(order.Number)!;
        var reloadedLine = reloaded.Lines.First(l => l.MenuItemId == "pepperoni");
        var totalAfter = s.Pricing.Calculate(reloaded).Total;

        Console.WriteLine($"  Мәзірдегі Үлкен Пепперони:     {Money(pepperoni.GetPrice(PizzaSize.Large))} → {Money(newPrice)}");
        Console.WriteLine($"  Тапсырыстағы баға (snapshot):  {Money(reloadedLine.UnitPriceSnapshot)}");
        Console.WriteLine($"  Тапсырыс сомасы:               {Money(totalBefore)} → {Money(totalAfter)}");
        if (totalBefore == totalAfter && reloadedLine.UnitPriceSnapshot == pepperoniLine.UnitPriceSnapshot)
        {
            Success("  ✔ Тапсырыстағы баға өзгерген жоқ: OrderLine бағаны snapshot ретінде сақтайды.");
        }
        else
        {
            Error("  ✘ Тапсырыс бағасы өзгеріп кетті!");
        }

        Pause();

        // е) Happy path through all statuses
        Step("е", "New → Preparing → OnTheWay → Delivered");
        foreach (var status in new[] { OrderStatus.Preparing, OrderStatus.OnTheWay, OrderStatus.Delivered })
        {
            s.Status.ChangeStatus(order, status);
        }

        Success($"  Қазіргі күйі: «{order.Status.ToKazakh()}». Preparing кезінде ингредиенттер қордан шегерілді.");
        Pause();

        // ж) Forbidden transition
        Step("ж", "Delivered → Preparing ауысуы");
        ExpectRejection(() => s.Status.ChangeStatus(order, OrderStatus.Preparing));
        Console.WriteLine($"  Күйі өзгерген жоқ: «{order.Status.ToKazakh()}»");
        Pause();

        // з) Revenue
        Step("з", "Түсім есебі (бүгін)");
        var report = s.Reports.GetDeliveredRevenue(s.Today, s.Today);
        Console.WriteLine($"  Жеткізілген тапсырыстар: {report.OrderCount}");
        Console.WriteLine($"  Жалпы түсім:             {Money(report.TotalRevenue)}");
        Console.WriteLine($"  Орташа чек:              {Money(report.AverageCheck)}");

        Console.WriteLine();
        Success("Демо аяқталды. Уақытша деректер өшіріледі.");
    }

    private static void Step(string letter, string title) => Header($"{letter}) {title}");

    private static void Pause() => ConsoleInput.ReadLine("\n▶ Жалғастыру үшін Enter басыңыз... ");

    /// <summary>Runs an action that must be refused by the system and shows the refusal.</summary>
    private static void ExpectRejection(Action action)
    {
        try
        {
            action();
            Error("  ✘ Күтілген бас тарту болмады!");
        }
        catch (Exception ex) when (ex is DomainException or ArgumentException)
        {
            Error($"  ✔ Жүйе рұқсат бермеді ({ex.GetType().Name}): {Describe(ex)}");
        }
    }

    private static T Require<T>(T? value, string name)
        where T : class =>
        value ?? throw new InvalidOperationException($"Демо үшін мәзірде «{name}» табылмады.");
}
