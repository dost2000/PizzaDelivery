using PizzaDelivery.Core.Domain;
using static PizzaDelivery.App.Ui.ConsoleInput;
using static PizzaDelivery.App.Ui.ConsoleOutput;

namespace PizzaDelivery.App.Ui;

internal sealed class ReportScreen(AppServices services)
{
    public void Show()
    {
        Header("Есептер");
        switch (ReadChoice("Есеп:", ["Танымал тағамдар", "Түсім (жеткізілген тапсырыстар)", "Күйлер бойынша жиынтық"]))
        {
            case 0: PopularItems(); break;
            case 1: Revenue(); break;
            case 2: StatusSummary(); break;
        }
    }

    private void PopularItems()
    {
        var top = ReadInt("Қанша позиция? (бос — 5): ", 1, 50, defaultValue: 5);
        var items = services.Reports.GetPopularItems(top);
        if (items.Count == 0)
        {
            Info("Әзірге сатылым жоқ.");
            return;
        }

        Header("Танымал тағамдар (жойылған тапсырыстарсыз)");
        Table(
            ["№", "Тағам", "Саны", "Сомасы"],
            items.Select((r, i) => (IReadOnlyList<string>)
                [(i + 1).ToString(), r.ItemName, r.TotalQuantity.ToString(), Money(r.TotalAmount)]),
            0, 2, 3);
    }

    private void Revenue()
    {
        var from = ReadDate("Басы (кк.аа.жжжж, бос — шектеусіз): ", null);
        var to = ReadDate("Соңы (кк.аа.жжжж, бос — шектеусіз): ", null);
        var report = services.Reports.GetDeliveredRevenue(from, to);

        Header("Түсім");
        Console.WriteLine($"  Кезең:              {from?.ToString("dd.MM.yyyy") ?? "басынан"} — {to?.ToString("dd.MM.yyyy") ?? "бүгінге дейін"}");
        Console.WriteLine($"  Жеткізілген:        {report.OrderCount} тапсырыс");
        Console.WriteLine($"  Жалпы түсім:        {Money(report.TotalRevenue)}");
        Console.WriteLine($"  Орташа чек:         {Money(report.AverageCheck)}");
    }

    private void StatusSummary()
    {
        var summary = services.Reports.GetStatusSummary();

        Header("Күйлер бойынша жиынтық");
        Table(
            ["Күй", "Саны"],
            summary
                .Select(s => (IReadOnlyList<string>)[s.Status.ToKazakh(), s.Count.ToString()])
                .Append(["Барлығы", summary.Sum(s => s.Count).ToString()]),
            1);
    }
}
