using PizzaDelivery.Core.Domain;
using static PizzaDelivery.App.Ui.ConsoleInput;
using static PizzaDelivery.App.Ui.ConsoleOutput;

namespace PizzaDelivery.App.Ui;

/// <summary>Queue, status change, search and history screens.</summary>
internal sealed class OrderScreens(AppServices services)
{
    public void ShowQueue()
    {
        Header("Белсенді тапсырыстар кезегі");
        var active = services.Queries.GetActive();
        if (active.Count == 0)
        {
            Info("Белсенді тапсырыс жоқ.");
            return;
        }

        OrderPrinter.PrintTable(active, services.Pricing);
    }

    public void ChangeStatus()
    {
        Header("Тапсырыстың күйін өзгерту");
        if (SelectOrder(services.Queries.GetActive(), "Белсенді тапсырыстар:") is not { } order)
        {
            return;
        }

        Console.WriteLine($"{order.Number}: қазіргі күйі «{order.Status.ToKazakh()}».");
        var allowed = services.Status.GetAllowedNext(order.Status);
        if (allowed.Count == 0)
        {
            Info("Бұл — соңғы күй, рұқсат етілген ауысу жоқ.");
        }

        var options = allowed.Select(s => s.ToKazakh()).Append("Басқа күйді қолмен енгізу").ToList();
        if (ReadChoice("Жаңа күй:", options) is not { } choice)
        {
            return;
        }

        OrderStatus target;
        if (choice < allowed.Count)
        {
            target = allowed[choice];
        }
        else
        {
            // Deliberately offers every status: the service is the one that rejects a wrong transition.
            var all = Enum.GetValues<OrderStatus>();
            if (ReadChoice("Кез келген күй (тексеруді сервис жасайды):", all.Select(s => s.ToKazakh()).ToList())
                is not { } manual)
            {
                return;
            }

            target = all[manual];
        }

        var reason = target == OrderStatus.Cancelled ? ReadOptional("Себебі (міндетті емес): ") : null;
        services.Status.ChangeStatus(order, target, reason); // saved and logged by StatusChanged subscribers
        Success("Күй өзгертілді және сақталды.");
    }

    public void Search()
    {
        Header("Іздеу");
        switch (ReadChoice("Іздеу түрі:", ["Нөмір бойынша", "Күн бойынша", "Күн аралығы бойынша"]))
        {
            case 0:
                var order = services.Queries.FindByNumber(ReadRequired("Тапсырыс нөмірі: "));
                if (order is null)
                {
                    Info("Мұндай нөмірлі тапсырыс табылмады.");
                }
                else
                {
                    Console.WriteLine();
                    OrderPrinter.PrintDetails(order, services.Pricing);
                }

                break;
            case 1:
                var date = ReadDate("Күн (кк.аа.жжжж, бос — бүгін): ", services.Today)!.Value;
                PrintFound(services.Queries.FindByDate(date), $"{date:dd.MM.yyyy} күні тапсырыс жоқ.");
                break;
            case 2:
                var from = ReadDate("Басы (кк.аа.жжжж, бос — бүгін): ", services.Today)!.Value;
                var to = ReadDate("Соңы (кк.аа.жжжж, бос — бүгін): ", services.Today)!.Value;
                PrintFound(services.Queries.FindByDateRange(from, to), "Бұл аралықта тапсырыс жоқ.");
                break;
        }
    }

    public void ShowHistory()
    {
        Header("Тапсырыс тарихы");
        var recent = services.Orders.GetAll().OrderByDescending(o => o.CreatedAt).Take(10).ToList();
        if (SelectOrder(recent, "Соңғы тапсырыстар:") is { } order)
        {
            Console.WriteLine();
            OrderPrinter.PrintHistory(order);
        }
    }

    private void PrintFound(IReadOnlyList<Order> orders, string emptyMessage)
    {
        if (orders.Count == 0)
        {
            Info(emptyMessage);
            return;
        }

        OrderPrinter.PrintTable(orders, services.Pricing);
    }

    /// <summary>Shows a numbered list; the operator types a list number or any order number.</summary>
    private Order? SelectOrder(IReadOnlyList<Order> candidates, string title)
    {
        if (candidates.Count > 0)
        {
            Console.WriteLine(title);
            OrderPrinter.PrintTable(candidates, services.Pricing);
        }

        var prompt = candidates.Count > 0
            ? "Тізімдегі № немесе тапсырыс нөмірі (бос — артқа): "
            : "Тапсырыс нөмірі (бос — артқа): ";

        while (true)
        {
            var input = ReadLine(prompt);
            if (input.Length == 0 || input == "0")
            {
                return null;
            }

            if (int.TryParse(input, out var index))
            {
                if (index >= 1 && index <= candidates.Count)
                {
                    return candidates[index - 1];
                }

                Error("Тізімде мұндай № жоқ.");
                continue;
            }

            if (services.Queries.FindByNumber(input) is { } found)
            {
                return found;
            }

            Error($"«{input}» нөмірлі тапсырыс табылмады.");
        }
    }
}
