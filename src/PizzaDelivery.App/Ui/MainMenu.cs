using static PizzaDelivery.App.Ui.ConsoleOutput;

namespace PizzaDelivery.App.Ui;

internal sealed class MainMenu(AppServices services)
{
    private readonly MenuView _menu = new(services);
    private readonly OrderWizard _wizard = new(services);
    private readonly OrderScreens _orders = new(services);
    private readonly ReportScreen _reports = new(services);
    private readonly InventoryScreen _inventory = new(services);
    private readonly DemoScenario _demo = new();

    public void Run()
    {
        try
        {
            Loop();
        }
        catch (InputClosedException)
        {
            // Input closed: exit quietly.
        }

        Console.WriteLine();
        Console.WriteLine("Сау болыңыз!");
    }

    private void Loop()
    {
        while (true)
        {
            Header("Pizza Delivery — оператор");
            Console.WriteLine("1. Мәзірді көру");
            Console.WriteLine("2. Жаңа тапсырыс");
            Console.WriteLine("3. Белсенді тапсырыстар кезегі");
            Console.WriteLine("4. Тапсырыстың күйін өзгерту");
            Console.WriteLine("5. Іздеу (нөмір / күн)");
            Console.WriteLine("6. Есептер");
            Console.WriteLine("7. Тапсырыс тарихы");
            Console.WriteLine("8. Қорды көру");
            Console.WriteLine("9. Қорды толықтыру");
            Console.WriteLine("10. Демо-сценарий");
            Console.WriteLine("0. Шығу");

            Action? action = ConsoleInput.ReadInt("Таңдаңыз: ", 0, 10) switch
            {
                10 => _demo.Run,
                8 => _inventory.Show,
                9 => _inventory.Restock,
                1 => _menu.Show,
                2 => _wizard.Run,
                3 => _orders.ShowQueue,
                4 => _orders.ChangeStatus,
                5 => _orders.Search,
                6 => _reports.Show,
                7 => _orders.ShowHistory,
                _ => null,
            };

            if (action is null)
            {
                return;
            }

            Safe(action);
        }
    }
}
