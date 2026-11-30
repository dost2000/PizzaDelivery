using System.Reflection;
using PizzaDelivery.Core.Domain;
using PizzaDelivery.Core.Exceptions;
using PizzaDelivery.Core.Services;

namespace PizzaDelivery.Tests;

public class OrderTests
{
    private static readonly ExtraSnapshot Cheese = new("extra-cheese", "Қосымша ірімшік", 500m);
    private static readonly ExtraSnapshot Bacon = new("bacon", "Бекон", 600m);

    [Fact]
    public void NewOrder_StartsInNew_WithOneHistoryEntry()
    {
        var order = TestOrders.Create();

        Assert.Equal(OrderStatus.New, order.Status);
        Assert.Equal(OrderStatus.New, Assert.Single(order.History).Status);
    }

    [Fact]
    public void LineTotal_IsUnitPlusExtras_TimesQuantity()
    {
        var order = TestOrders.Create();

        var line = order.AddLine(4200m, quantity: 2, Cheese, Bacon);

        Assert.Equal((4200m + 500m + 600m) * 2, line.LineTotal);
        Assert.Equal(line.LineTotal, order.Subtotal);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-100)]
    public void NonPositiveQuantity_OnCreate_ThrowsWithKazakhMessage(int quantity)
    {
        var order = TestOrders.Create();

        var ex = Assert.Throws<ArgumentOutOfRangeException>(() => order.AddLine(2000m, quantity));

        Assert.StartsWith(OrderLine.QuantityMustBePositiveMessage, ex.Message);
        Assert.Empty(order.Lines);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void NonPositiveQuantity_OnChange_ThrowsAndKeepsQuantity(int quantity)
    {
        var order = TestOrders.Create();
        var line = order.AddLine(2000m, quantity: 3);

        Assert.Throws<ArgumentOutOfRangeException>(() => order.ChangeLineQuantity(line.Id, quantity));

        Assert.Equal(3, line.Quantity);
    }

    [Fact]
    public void ChangeLineQuantity_And_RemoveLine_Work()
    {
        var order = TestOrders.Create();
        var line = order.AddLine(2000m);
        var other = order.AddLine(1000m);

        order.ChangeLineQuantity(line.Id, 4);
        order.RemoveLine(other.Id);

        Assert.Equal(8000m, order.Subtotal);
        Assert.Single(order.Lines);
    }

    [Fact]
    public void ChangeLineExtras_ReplacesExtras_AndRejectsDuplicates()
    {
        var order = TestOrders.Create();
        var line = order.AddLine(2000m, 1, Cheese);

        order.ChangeLineExtras(line.Id, [Bacon]);
        Assert.Equal([Bacon], line.Extras);

        Assert.Throws<ArgumentException>(() => order.ChangeLineExtras(line.Id, [Cheese, Cheese]));
        Assert.Equal([Bacon], line.Extras);
    }

    [Theory]
    [InlineData(OrderStatus.Preparing)]
    [InlineData(OrderStatus.OnTheWay)]
    [InlineData(OrderStatus.Delivered)]
    [InlineData(OrderStatus.Cancelled)]
    public void Composition_CanOnlyChangeInNew(OrderStatus status)
    {
        var order = TestOrders.Create();
        var line = order.AddLine(2000m, 1, Cheese);
        order.SetStatus(status, reason: null);
        var extra = new OrderLine(Guid.NewGuid(), "veggie", "Вегетариандық", PizzaSize.Small, 2400m, [], 1);

        Assert.Throws<OrderLockedException>(() => order.AddLine(extra));
        Assert.Throws<OrderLockedException>(() => order.RemoveLine(line.Id));
        Assert.Throws<OrderLockedException>(() => order.ChangeLineQuantity(line.Id, 5));
        Assert.Throws<OrderLockedException>(() => order.ChangeLineExtras(line.Id, []));

        Assert.Single(order.Lines);
        Assert.Equal(1, line.Quantity);
        Assert.Equal([Cheese], line.Extras);
    }

    [Fact]
    public void UnknownLine_ThrowsLineNotFound()
    {
        var order = TestOrders.Create();

        Assert.Throws<OrderLineNotFoundException>(() => order.RemoveLine(Guid.NewGuid()));
        Assert.Throws<OrderLineNotFoundException>(() => order.ChangeLineQuantity(Guid.NewGuid(), 1));
    }

    [Fact]
    public void SameLine_CannotBeAddedTwice()
    {
        var order = TestOrders.Create();
        var line = order.AddLine(2000m);

        Assert.Throws<ArgumentException>(() => order.AddLine(line));
    }

    [Fact]
    public void Collections_AreReadOnlyWrappers()
    {
        var order = TestOrders.Create();
        var line = order.AddLine(2000m, 1, Cheese);

        Assert.True(((ICollection<OrderLine>)order.Lines).IsReadOnly);
        Assert.True(((ICollection<StatusHistoryEntry>)order.History).IsReadOnly);
        Assert.True(((ICollection<ExtraSnapshot>)line.Extras).IsReadOnly);
        Assert.IsNotType<List<OrderLine>>(order.Lines);
    }

    [Fact]
    public void Status_CanOnlyBeChangedInsideCore()
    {
        var status = typeof(Order).GetProperty(nameof(Order.Status))!;
        var setStatus = typeof(Order).GetMethod("SetStatus", BindingFlags.Instance | BindingFlags.NonPublic)!;

        Assert.Null(status.GetSetMethod(nonPublic: false)); // private set
        Assert.True(setStatus.IsAssembly);                  // internal
    }

    [Fact]
    public void Restore_RejectsStatusThatDoesNotMatchHistory()
    {
        var zone = TestOrders.Zone();
        var now = DateTimeOffset.UtcNow;

        Assert.Throws<ArgumentException>(() => Order.Restore(
            "P-1", now, "А", "1", "Б", zone, OrderStatus.Delivered, null, [],
            [new StatusHistoryEntry(OrderStatus.New, now, null)]));
        Assert.Throws<ArgumentException>(() => Order.Restore(
            "P-1", now, "А", "1", "Б", zone, OrderStatus.New, null, [], []));
    }

    [Fact]
    public void BlankCustomerData_IsRejected()
    {
        Assert.Throws<ArgumentException>(() => new Order("P-1", DateTimeOffset.UtcNow, " ", "1", "Б", TestOrders.Zone()));
        Assert.Throws<ArgumentException>(() => new Order("", DateTimeOffset.UtcNow, "А", "1", "Б", TestOrders.Zone()));
    }
}
