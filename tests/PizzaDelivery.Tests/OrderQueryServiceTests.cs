using PizzaDelivery.Core.Domain;
using PizzaDelivery.Core.Services;

namespace PizzaDelivery.Tests;

public class OrderQueryServiceTests
{
    private readonly OrderQueryService _queries = new(TestData.SampleOrders(), TimeZoneInfo.Utc);

    [Theory]
    [InlineData("P-20261130-0002")]
    [InlineData("p-20261130-0002")]
    [InlineData("  P-20261130-0002 ")]
    public void FindByNumber_IgnoresCaseAndSpaces(string number)
    {
        var order = _queries.FindByNumber(number);

        Assert.NotNull(order);
        Assert.Equal("P-20261130-0002", order.Number);
    }

    [Fact]
    public void FindByNumber_Unknown_ReturnsNull()
    {
        Assert.Null(_queries.FindByNumber("P-20991231-0001"));
    }

    [Fact]
    public void FindByDate_ReturnsThatDayOnly_SortedByTime()
    {
        var orders = _queries.FindByDate(new DateOnly(2026, 11, 30));

        Assert.Equal(
            ["P-20261130-0001", "P-20261130-0002", "P-20261130-0003", "P-20261130-0004"],
            orders.Select(o => o.Number));
    }

    [Fact]
    public void FindByDate_NoOrders_ReturnsEmpty()
    {
        Assert.Empty(_queries.FindByDate(new DateOnly(2026, 11, 27)));
    }

    [Fact]
    public void FindByDateRange_IsInclusive()
    {
        var orders = _queries.FindByDateRange(new DateOnly(2026, 11, 28), new DateOnly(2026, 11, 29));

        Assert.Equal(["P-20261128-0001", "P-20261129-0001"], orders.Select(o => o.Number));
    }

    [Fact]
    public void FindByDateRange_FromAfterTo_Throws()
    {
        Assert.Throws<ArgumentException>(
            () => _queries.FindByDateRange(new DateOnly(2026, 11, 30), new DateOnly(2026, 11, 28)));
    }

    [Fact]
    public void FindByDate_UsesGivenTimeZone()
    {
        // 29.11 20:00 UTC is already 30.11 01:00 in UTC+5.
        var repo = new InMemoryOrderRepository();
        repo.Add(new OrderBuilder().CreatedAt(new DateTimeOffset(2026, 11, 29, 20, 0, 0, TimeSpan.Zero)).Build());
        var utcPlus5 = TimeZoneInfo.CreateCustomTimeZone("UTC+5", TimeSpan.FromHours(5), "UTC+5", "UTC+5");

        Assert.Single(new OrderQueryService(repo, utcPlus5).FindByDate(new DateOnly(2026, 11, 30)));
        Assert.Empty(new OrderQueryService(repo, TimeZoneInfo.Utc).FindByDate(new DateOnly(2026, 11, 30)));
    }

    [Fact]
    public void GetActive_IsQueueOfNewPreparingOnTheWay_OldestFirst()
    {
        var active = _queries.GetActive();

        Assert.Equal(["P-20261130-0001", "P-20261130-0002", "P-20261130-0003"], active.Select(o => o.Number));
        Assert.All(active, o => Assert.Contains(o.Status, new[] { OrderStatus.New, OrderStatus.Preparing, OrderStatus.OnTheWay }));
    }

    [Theory]
    [InlineData(OrderStatus.New, 1)]
    [InlineData(OrderStatus.Preparing, 1)]
    [InlineData(OrderStatus.OnTheWay, 1)]
    [InlineData(OrderStatus.Delivered, 2)]
    [InlineData(OrderStatus.Cancelled, 1)]
    public void FilterByStatus_ReturnsOnlyThatStatus(OrderStatus status, int expectedCount)
    {
        var orders = _queries.FilterByStatus(status);

        Assert.Equal(expectedCount, orders.Count);
        Assert.All(orders, o => Assert.Equal(status, o.Status));
    }

    [Fact]
    public void Results_AreReadOnly()
    {
        Assert.True(((ICollection<Order>)_queries.GetActive()).IsReadOnly);
    }
}
