using PizzaDelivery.Core.Domain;
using PizzaDelivery.Core.Exceptions;
using PizzaDelivery.Core.Services;

namespace PizzaDelivery.Tests;

public class OrderStatusServiceTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 30, 12, 0, 0, TimeSpan.Zero);

    private readonly OrderStatusService _service = new(new FixedTimeProvider(Now));
    private readonly List<OrderStatusChangedEventArgs> _events = [];

    public OrderStatusServiceTests()
    {
        _service.StatusChanged += (_, e) => _events.Add(e);
    }

    [Theory]
    [InlineData(OrderStatus.New, OrderStatus.Preparing)]
    [InlineData(OrderStatus.New, OrderStatus.Cancelled)]
    [InlineData(OrderStatus.Preparing, OrderStatus.OnTheWay)]
    [InlineData(OrderStatus.Preparing, OrderStatus.Cancelled)]
    [InlineData(OrderStatus.OnTheWay, OrderStatus.Delivered)]
    public void AllowedTransition_ChangesStatus_WritesHistory_RaisesEvent(OrderStatus from, OrderStatus to)
    {
        var order = OrderIn(from);
        var historyBefore = order.History.Count;

        Assert.True(_service.CanTransition(from, to));
        _service.ChangeStatus(order, to, "  себеп  ");

        Assert.Equal(to, order.Status);
        Assert.Equal(historyBefore + 1, order.History.Count);
        Assert.Equal(new StatusHistoryEntry(to, Now, "себеп"), order.History[^1]);

        var e = Assert.Single(_events);
        Assert.Equal(order.Number, e.OrderNumber);
        Assert.Equal(from, e.OldStatus);
        Assert.Equal(to, e.NewStatus);
        Assert.Equal(Now, e.ChangedAt);
        Assert.Equal("себеп", e.Reason);
    }

    [Theory]
    [InlineData(OrderStatus.New, OrderStatus.New)]
    [InlineData(OrderStatus.New, OrderStatus.OnTheWay)]
    [InlineData(OrderStatus.New, OrderStatus.Delivered)]
    [InlineData(OrderStatus.Preparing, OrderStatus.New)]
    [InlineData(OrderStatus.Preparing, OrderStatus.Preparing)]
    [InlineData(OrderStatus.Preparing, OrderStatus.Delivered)]
    [InlineData(OrderStatus.OnTheWay, OrderStatus.New)]
    [InlineData(OrderStatus.OnTheWay, OrderStatus.Preparing)]
    [InlineData(OrderStatus.OnTheWay, OrderStatus.OnTheWay)]
    [InlineData(OrderStatus.OnTheWay, OrderStatus.Cancelled)]
    [InlineData(OrderStatus.Delivered, OrderStatus.New)]
    [InlineData(OrderStatus.Delivered, OrderStatus.Preparing)]
    [InlineData(OrderStatus.Delivered, OrderStatus.OnTheWay)]
    [InlineData(OrderStatus.Delivered, OrderStatus.Delivered)]
    [InlineData(OrderStatus.Delivered, OrderStatus.Cancelled)]
    [InlineData(OrderStatus.Cancelled, OrderStatus.New)]
    [InlineData(OrderStatus.Cancelled, OrderStatus.Preparing)]
    [InlineData(OrderStatus.Cancelled, OrderStatus.OnTheWay)]
    [InlineData(OrderStatus.Cancelled, OrderStatus.Delivered)]
    [InlineData(OrderStatus.Cancelled, OrderStatus.Cancelled)]
    public void ForbiddenTransition_Throws_AndChangesNothing(OrderStatus from, OrderStatus to)
    {
        var order = OrderIn(from);
        var historyBefore = order.History.Count;

        Assert.False(_service.CanTransition(from, to));
        var ex = Assert.Throws<InvalidStatusTransitionException>(() => _service.ChangeStatus(order, to));

        Assert.Equal(from, ex.From);
        Assert.Equal(to, ex.To);
        Assert.Equal(from, order.Status);
        Assert.Equal(historyBefore, order.History.Count);
        Assert.Empty(_events);
    }

    [Fact]
    public void ForbiddenTransition_HasKazakhMessage()
    {
        var order = OrderIn(OrderStatus.Delivered);

        var ex = Assert.Throws<InvalidStatusTransitionException>(
            () => _service.ChangeStatus(order, OrderStatus.Preparing));

        Assert.Equal("«Жеткізілді» күйінен «Дайындалуда» күйіне ауысуға болмайды", ex.Message);
    }

    [Fact]
    public void EmptyOrder_CannotBeConfirmed_ButCanBeCancelled()
    {
        var order = TestOrders.Create();

        Assert.Throws<EmptyOrderException>(() => _service.ChangeStatus(order, OrderStatus.Preparing));
        Assert.Equal(OrderStatus.New, order.Status);
        Assert.Single(order.History);
        Assert.Empty(_events);

        _service.ChangeStatus(order, OrderStatus.Cancelled, "Клиент бас тартты");
        Assert.Equal(OrderStatus.Cancelled, order.Status);
    }

    [Fact]
    public void FullPath_IsRecordedInHistoryInOrder()
    {
        var order = TestOrders.Create();
        order.AddLine(2000m);

        _service.ChangeStatus(order, OrderStatus.Preparing);
        _service.ChangeStatus(order, OrderStatus.OnTheWay);
        _service.ChangeStatus(order, OrderStatus.Delivered);

        Assert.Equal(
            [OrderStatus.New, OrderStatus.Preparing, OrderStatus.OnTheWay, OrderStatus.Delivered],
            order.History.Select(h => h.Status));
        Assert.Equal(3, _events.Count);
    }

    [Fact]
    public void GetAllowedNext_MatchesTable_AndCannotBeModified()
    {
        Assert.Equal([OrderStatus.Preparing, OrderStatus.Cancelled], _service.GetAllowedNext(OrderStatus.New));
        Assert.Equal([OrderStatus.OnTheWay, OrderStatus.Cancelled], _service.GetAllowedNext(OrderStatus.Preparing));
        Assert.Equal([OrderStatus.Delivered], _service.GetAllowedNext(OrderStatus.OnTheWay));
        Assert.Empty(_service.GetAllowedNext(OrderStatus.Delivered));
        Assert.Empty(_service.GetAllowedNext(OrderStatus.Cancelled));

        var next = (IList<OrderStatus>)_service.GetAllowedNext(OrderStatus.New);
        Assert.Throws<NotSupportedException>(() => next[0] = OrderStatus.Delivered);
    }

    [Theory]
    [InlineData(OrderStatus.New, "Жаңа")]
    [InlineData(OrderStatus.Preparing, "Дайындалуда")]
    [InlineData(OrderStatus.OnTheWay, "Жолда")]
    [InlineData(OrderStatus.Delivered, "Жеткізілді")]
    [InlineData(OrderStatus.Cancelled, "Жойылды")]
    public void ToKazakh_ReturnsKazakhName(OrderStatus status, string expected)
    {
        Assert.Equal(expected, status.ToKazakh());
    }

    /// <summary>A non-empty order already in the given status (set directly, bypassing the service).</summary>
    private static Order OrderIn(OrderStatus status)
    {
        var order = TestOrders.Create();
        order.AddLine(2000m);
        if (status != OrderStatus.New)
        {
            order.SetStatus(status, reason: null, Now.AddMinutes(-5));
        }

        return order;
    }
}
