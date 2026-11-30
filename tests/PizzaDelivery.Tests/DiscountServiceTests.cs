using PizzaDelivery.Core.Discounts;
using PizzaDelivery.Core.Domain;
using PizzaDelivery.Core.Exceptions;
using PizzaDelivery.Core.Services;

namespace PizzaDelivery.Tests;

public class DiscountServiceTests
{
    private readonly DiscountService _discounts = new(DiscountRuleCatalog.CreateDefault());

    [Fact]
    public void ApplyCode_IgnoresCaseAndSpaces_StoresCanonicalCode()
    {
        var order = TestOrders.Create();
        order.AddLine(6000m);

        _discounts.ApplyCode(order, "  pizza10 ");

        Assert.Equal("PIZZA10", order.AppliedDiscountCode);
    }

    [Theory]
    [InlineData("FREE100")]
    [InlineData("")]
    [InlineData("   ")]
    public void UnknownCode_Throws(string code)
    {
        var order = TestOrders.Create();
        order.AddLine(6000m);

        var ex = Assert.Throws<DiscountException>(() => _discounts.ApplyCode(order, code));

        Assert.Equal(DiscountService.UnknownCodeMessage, ex.Reason);
        Assert.Null(order.AppliedDiscountCode);
    }

    [Fact]
    public void RemoveCode_InNew_AllowsApplyingAgain()
    {
        var order = TestOrders.Create();
        order.AddLine(6000m);
        _discounts.ApplyCode(order, "PIZZA10");

        Assert.True(_discounts.RemoveCode(order));
        Assert.Null(order.AppliedDiscountCode);
        Assert.False(_discounts.RemoveCode(order));

        _discounts.ApplyCode(order, "PIZZA10");
        Assert.Equal("PIZZA10", order.AppliedDiscountCode);
    }

    [Theory]
    [InlineData(OrderStatus.Preparing)]
    [InlineData(OrderStatus.OnTheWay)]
    [InlineData(OrderStatus.Delivered)]
    [InlineData(OrderStatus.Cancelled)]
    public void ApplyAndRemove_OutsideNew_ThrowOrderLocked(OrderStatus status)
    {
        var order = TestOrders.Create();
        order.AddLine(6000m);
        _discounts.ApplyCode(order, "PIZZA10");
        order.SetStatus(status, reason: null);

        Assert.Throws<OrderLockedException>(() => _discounts.RemoveCode(order));
        Assert.Throws<OrderLockedException>(() => _discounts.ApplyCode(order, "PIZZA10"));
        Assert.Equal("PIZZA10", order.AppliedDiscountCode);
    }
}
