using PizzaDelivery.Core.Discounts;
using PizzaDelivery.Core.Domain;
using PizzaDelivery.Core.Services;

namespace PizzaDelivery.Tests;

public class ReportServiceTests
{
    private readonly ReportService _reports = Create(TestData.SampleOrders());

    [Fact]
    public void PopularItems_ExcludeCancelled_SortedByQuantity()
    {
        var items = _reports.GetPopularItems();

        // Without the exclusion Пепперони would be first (1 + 2 + 5 cancelled = 8 > 6).
        Assert.Equal(
            [
                new PopularItemReport("Маргарита", 6, 17_400m),   // 2 + 1 + 3
                new PopularItemReport("Пепперони", 3, 10_200m),   // 1 + 2
                new PopularItemReport("Төрт ірімшік", 1, 3_800m),
            ],
            items);
    }

    [Fact]
    public void PopularItems_TakesTop()
    {
        var items = _reports.GetPopularItems(top: 2);

        Assert.Equal(["Маргарита", "Пепперони"], items.Select(i => i.ItemName));
    }

    [Fact]
    public void PopularItems_SameName_DifferentSizes_AreOneGroup()
    {
        var repo = new InMemoryOrderRepository();
        repo.Add(new OrderBuilder()
            .WithLine("Маргарита", 2200m, 1, PizzaSize.Small)
            .WithLine("Маргарита", 3600m, 2, PizzaSize.Large)
            .Build());

        var item = Assert.Single(Create(repo).GetPopularItems());

        Assert.Equal(new PopularItemReport("Маргарита", 3, 9_400m), item);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void PopularItems_NonPositiveTop_Throws(int top)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => _reports.GetPopularItems(top));
    }

    [Fact]
    public void DeliveredRevenue_AllTime_UsesPricingTotals()
    {
        var report = _reports.GetDeliveredRevenue(null, null);

        // 9200 (free delivery) + 6920 (6800 - 680 PIZZA10 + 800 delivery)
        Assert.Equal(new RevenueReport(null, null, 2, 16_120m, 8_060m), report);
    }

    [Fact]
    public void DeliveredRevenue_FiltersByDate()
    {
        var day29 = new DateOnly(2026, 11, 29);

        Assert.Equal(new RevenueReport(day29, day29, 1, 6_920m, 6_920m), _reports.GetDeliveredRevenue(day29, day29));
        Assert.Equal(1, _reports.GetDeliveredRevenue(from: day29, to: null).OrderCount);
        Assert.Equal(2, _reports.GetDeliveredRevenue(from: null, to: day29).OrderCount);
    }

    [Fact]
    public void DeliveredRevenue_NoDeliveredOrders_AverageIsZero()
    {
        var day30 = new DateOnly(2026, 11, 30); // only non-delivered orders that day

        Assert.Equal(new RevenueReport(day30, day30, 0, 0m, 0m), _reports.GetDeliveredRevenue(day30, day30));
    }

    [Fact]
    public void DeliveredRevenue_AverageIsRoundedToWholeTenge()
    {
        var repo = new InMemoryOrderRepository();
        repo.Add(new OrderBuilder().WithNumber("A").WithZone(0m, null).WithLine("X", 1000m).InStatus(OrderStatus.Delivered).Build());
        repo.Add(new OrderBuilder().WithNumber("B").WithZone(0m, null).WithLine("X", 1001m).InStatus(OrderStatus.Delivered).Build());

        Assert.Equal(1001m, Create(repo).GetDeliveredRevenue().AverageCheck); // 1000.5 -> 1001
    }

    [Fact]
    public void DeliveredRevenue_FromAfterTo_Throws()
    {
        Assert.Throws<ArgumentException>(
            () => _reports.GetDeliveredRevenue(new DateOnly(2026, 11, 30), new DateOnly(2026, 11, 1)));
    }

    [Fact]
    public void StatusSummary_CountsEveryStatus()
    {
        var summary = _reports.GetStatusSummary();

        Assert.Equal(
            [
                new StatusCountReport(OrderStatus.New, 1),
                new StatusCountReport(OrderStatus.Preparing, 1),
                new StatusCountReport(OrderStatus.OnTheWay, 1),
                new StatusCountReport(OrderStatus.Delivered, 2),
                new StatusCountReport(OrderStatus.Cancelled, 1),
            ],
            summary);
    }

    [Fact]
    public void StatusSummary_EmptyRepository_AllZero()
    {
        var summary = Create(new InMemoryOrderRepository()).GetStatusSummary();

        Assert.Equal(Enum.GetValues<OrderStatus>().Length, summary.Count);
        Assert.All(summary, s => Assert.Equal(0, s.Count));
    }

    private static ReportService Create(InMemoryOrderRepository repo) =>
        new(repo, new PricingService(DiscountRuleCatalog.CreateDefault()), TimeZoneInfo.Utc);
}
