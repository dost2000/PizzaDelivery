using PizzaDelivery.Infrastructure;
using PizzaDelivery.Core.Domain;
using static PizzaDelivery.App.Ui.ConsoleInput;
using static PizzaDelivery.App.Ui.ConsoleOutput;

namespace PizzaDelivery.App.Ui;

/// <summary>
/// New order: customer → address → zone → cart → promo code → bill → confirm.
/// The order lives only in memory until it is confirmed; then it is saved to the repository.
/// </summary>
internal sealed class OrderWizard(AppServices services)
{
    public void Run()
    {
        Header("Жаңа тапсырыс");
        var customer = ReadRequired("Клиент аты: ");
        var phone = ReadRequired("Телефон: ");
        var address = ReadRequired("Мекенжай: ");

        // The console has no map: the delivery point is the centre of the chosen Almaty district.
        var districts = AlmatyDistricts.All;
        if (ReadChoice("Алматының қай ауданы?", districts.Select(d => d.Name).ToList()) is not { } districtIndex)
        {
            Info("Тапсырыс жасаудан бас тартылды.");
            return;
        }

        var quote = services.Delivery.Quote(districts[districtIndex].Center);
        Info($"Жеткізу: {MenuView.Describe(quote)}");

        var order = new Order(
            services.Numbers.Next(),
            services.Clock.GetUtcNow(),
            customer,
            phone,
            address,
            quote.ToSnapshot());
        Success($"{order.Number} тапсырысы ашылды. Позицияларды қосыңыз.");

        while (true)
        {
            Header($"{order.Number} — себет");
            OrderPrinter.PrintCart(order);
            if (order.Lines.Count > 0)
            {
                Console.WriteLine();
                OrderPrinter.PrintBill(order, services.Pricing.Calculate(order));
            }

            Console.WriteLine();
            Console.WriteLine("1. Позиция қосу");
            Console.WriteLine("2. Себетті өзгерту (саны, қоспалар, жою)");
            Console.WriteLine(order.AppliedDiscountCode is null ? "3. Промокод енгізу" : "3. Промокодты алып тастау");
            Console.WriteLine("4. Есеп шотын көрсету");
            Console.WriteLine("5. Растау");
            Console.WriteLine("0. Бас тарту");

            var done = false;
            switch (ReadInt("Таңдаңыз: ", 0, 5))
            {
                case 1: Safe(() => AddItem(order)); break;
                case 2: Safe(() => EditCart(order)); break;
                case 3: Safe(() => PromoCode(order)); break;
                case 4: ShowBill(order); break;
                case 5: Safe(() => done = Confirm(order)); break;
                case 0: done = ReadYesNo("Тапсырыстан бас тартасыз ба? Ол сақталмайды (и/ж): "); break;
            }

            if (done)
            {
                return;
            }
        }
    }

    private void AddItem(Order order)
    {
        var items = services.Menu.GetMenuItems();
        var outOfStock = MenuView.OutOfStockById(services.Inventory);
        var labels = items
            .Select(i => !i.IsAvailable ? $"{i.Name} [стоп-лист]"
                : outOfStock.TryGetValue(i.Id, out var warning) ? $"{i.Name}  {warning}"
                : $"{i.Name} ({i.Category})")
            .ToList();
        if (ReadChoice("Позиция:", labels) is not { } itemIndex)
        {
            return;
        }

        var item = items[itemIndex];
        services.Cart.EnsureCanOrder(item); // stop-listed item: error now, before asking size and extras

        var sizes = item.Prices.Keys.OrderBy(s => s).ToList();
        var sizeIndex = sizes.Count == 1
            ? 0
            : ReadChoice("Өлшем:", sizes.Select(s => $"{s.ToKazakh()} — {Money(item.Prices[s])}").ToList());
        if (sizeIndex is null)
        {
            return;
        }

        var allowed = AllowedExtras(item);
        var extras = new List<Extra>();
        if (allowed.Count > 0)
        {
            Console.WriteLine("Қоспалар:");
            for (var i = 0; i < allowed.Count; i++)
            {
                Console.WriteLine($"  {i + 1}. {allowed[i].Name} — {Money(allowed[i].Price)}");
            }

            extras = ReadMultiChoice("Қоспа нөмірлері үтір арқылы (бос — қоспасыз): ", allowed.Count)
                .Select(i => allowed[i])
                .ToList();
        }

        var quantity = ReadInt("Саны: ", 1, 99);

        // Stock is only reserved when the kitchen starts (New → Preparing); here it is a warning.
        var shortages = services.Inventory.CheckAvailability(item, sizes[sizeIndex.Value], extras, quantity);
        if (shortages.Count > 0)
        {
            Info($"⚠ Қойма жеткіліксіз: {MenuView.DescribeShortages(shortages)}.");
            Info("  Мұндай тапсырысты асханаға жіберу мүмкін болмайды, егер қор толықтырылмаса.");
            if (!ReadYesNo("Бәрібір себетке қосу керек пе? (и/ж): "))
            {
                return;
            }
        }

        var line = services.Cart.CreateLine(item, sizes[sizeIndex.Value], extras, quantity);
        order.AddLine(line);
        Success($"{line.ItemNameSnapshot} ({line.Size.ToKazakh()}) × {line.Quantity} қосылды.");
    }

    private void EditCart(Order order)
    {
        if (order.Lines.Count == 0)
        {
            Info("Себет бос.");
            return;
        }

        var lineLabels = order.Lines
            .Select(l => $"{l.ItemNameSnapshot} ({l.Size.ToKazakh()}) × {l.Quantity} — {Money(l.LineTotal)}")
            .ToList();
        if (ReadChoice("Қай позиция?", lineLabels) is not { } lineIndex)
        {
            return;
        }

        var line = order.Lines[lineIndex];
        switch (ReadChoice("Әрекет:", ["Санын өзгерту", "Қоспа қосу", "Қоспаны алу", "Позицияны жою"]))
        {
            case 0:
                order.ChangeLineQuantity(line.Id, ReadInt($"Жаңа саны (қазір {line.Quantity}): ", 1, 99));
                Success("Саны өзгертілді.");
                break;
            case 1:
                AddExtra(order, line);
                break;
            case 2:
                RemoveExtra(order, line);
                break;
            case 3:
                if (ReadYesNo($"«{line.ItemNameSnapshot}» позициясын жоясыз ба? (и/ж): "))
                {
                    order.RemoveLine(line.Id);
                    Success("Позиция жойылды.");
                }

                break;
        }
    }

    private void AddExtra(Order order, OrderLine line)
    {
        var item = services.Menu.FindMenuItem(line.MenuItemId);
        if (item is null)
        {
            Info("Бұл позиция мәзірде енді жоқ, оған қоспа қосу мүмкін емес.");
            return;
        }

        var candidates = AllowedExtras(item).Where(e => !line.HasExtra(e.Id)).ToList();
        if (candidates.Count == 0)
        {
            Info("Бұл позицияға қосуға болатын қоспа қалмады.");
            return;
        }

        if (ReadChoice("Қоспа:", candidates.Select(e => $"{e.Name} — {Money(e.Price)}").ToList()) is not { } index)
        {
            return;
        }

        // Existing extras keep their snapshots; only the new one is checked and copied from the menu.
        var added = services.Cart.CreateExtraSnapshots(item, [candidates[index]]);
        order.ChangeLineExtras(line.Id, line.Extras.Concat(added).ToList());
        Success($"«{candidates[index].Name}» қосылды.");
    }

    private static void RemoveExtra(Order order, OrderLine line)
    {
        if (line.Extras.Count == 0)
        {
            Info("Бұл позицияда қоспа жоқ.");
            return;
        }

        if (ReadChoice("Қай қоспаны алу керек?", line.Extras.Select(e => e.Name).ToList()) is not { } index)
        {
            return;
        }

        var removed = line.Extras[index];
        order.ChangeLineExtras(line.Id, line.Extras.Where(e => e.ExtraId != removed.ExtraId).ToList());
        Success($"«{removed.Name}» алынды.");
    }

    private void PromoCode(Order order)
    {
        if (order.AppliedDiscountCode is { } current)
        {
            if (ReadYesNo($"«{current}» промокодын алып тастайсыз ба? (и/ж): "))
            {
                services.Discounts.RemoveCode(order);
                Success("Промокод алынды.");
            }

            return;
        }

        services.Discounts.ApplyCode(order, ReadRequired("Промокод: "));
        Success($"«{order.AppliedDiscountCode}» қолданылды: −{Money(services.Pricing.Calculate(order).Discount)}");
    }

    private void ShowBill(Order order)
    {
        Header("Есеп шоты");
        OrderPrinter.PrintDetails(order, services.Pricing);
    }

    private bool Confirm(Order order)
    {
        order.EnsureCanBeConfirmed();
        ShowBill(order);

        var shortages = services.Inventory.CheckAvailability(order);
        if (shortages.Count > 0)
        {
            Info($"⚠ Бүкіл тапсырысқа қор жетпейді: {MenuView.DescribeShortages(shortages)}.");
        }

        if (!ReadYesNo("Тапсырысты растайсыз ба? (и/ж): "))
        {
            return false;
        }

        services.Orders.Add(order);
        Success($"{order.Number} тапсырысы қабылданып, кезекке қойылды.");
        return true;
    }

    private List<Extra> AllowedExtras(MenuItem item) =>
        item.AllowedExtraIds
            .Select(services.Menu.FindExtra)
            .OfType<Extra>()
            .ToList();
}
