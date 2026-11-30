using PizzaDelivery.Core.Discounts;
using PizzaDelivery.Core.Domain;
using PizzaDelivery.Core.Exceptions;
using PizzaDelivery.Core.Services;

namespace PizzaDelivery.Tests;

public class PricingServiceTests
{
    private static readonly DiscountRuleCatalog Rules = new(
    [
        new Percent10Rule(),
        new FixedDiscountRule("HUGE", 1_000_000m),
        new FixedDiscountRule("NEGATIVE", -500m),
    ]);

    private readonly PricingService _pricing = new(Rules);
    private readonly DiscountService _discounts = new(Rules);

    [Fact]
    public void WithoutDiscount_SubtotalPlusDelivery()
    {
        var order = TestOrders.Create();
        order.AddLine(1500m, quantity: 2, new ExtraSnapshot("cheese", "Ірімшік", 500m)); // (1500+500)*2 = 4000

        var price = _pricing.Calculate(order);

        Assert.Equal(new OrderPriceBreakdown(4000m, 0m, 800m, 4800m), price);
    }

    [Fact]
    public void WithDiscount_TenPercentOfPositions_DeliveryNotDiscounted()
    {
        var order = TestOrders.Create();
        order.AddLine(3000m, quantity: 2); // 6000
        _discounts.ApplyCode(order, "PIZZA10");

        var price = _pricing.Calculate(order);

        Assert.Equal(new OrderPriceBreakdown(6000m, 600m, 800m, 6200m), price);
    }

    [Fact]
    public void Discount_AtExactThreshold_Applies()
    {
        var order = TestOrders.Create();
        order.AddLine(5000m);
        _discounts.ApplyCode(order, "PIZZA10");

        Assert.Equal(500m, _pricing.Calculate(order).Discount);
    }

    [Fact]
    public void BelowThreshold_CodeCannotBeApplied()
    {
        var order = TestOrders.Create();
        order.AddLine(4999m);

        Assert.Throws<DiscountException>(() => _discounts.ApplyCode(order, "PIZZA10"));
        Assert.Null(order.AppliedDiscountCode);
        Assert.Equal(0m, _pricing.Calculate(order).Discount);
    }

    [Fact]
    public void DropsBelowThreshold_AfterApplying_DiscountBecomesZero()
    {
        var order = TestOrders.Create();
        order.AddLine(3000m);
        var second = order.AddLine(3000m);
        _discounts.ApplyCode(order, "PIZZA10");

        order.RemoveLine(second.Id);
        var price = _pricing.Calculate(order);

        Assert.Equal("PIZZA10", order.AppliedDiscountCode);
        Assert.Equal(new OrderPriceBreakdown(3000m, 0m, 800m, 3800m), price);
    }

    [Theory]
    [InlineData(4999, 800)]
    [InlineData(5000, 0)]
    [InlineData(7000, 0)]
    public void FreeDelivery_FromZoneThreshold(int subtotal, int expectedFee)
    {
        var order = TestOrders.Create(TestOrders.Zone(fee: 800m, freeFrom: 5000m));
        order.AddLine(subtotal);

        var price = _pricing.Calculate(order);

        Assert.Equal(expectedFee, price.DeliveryFee);
        Assert.Equal(subtotal + expectedFee, price.Total);
    }

    [Fact]
    public void FreeDelivery_IsCheckedAgainstSubtotalBeforeDiscount()
    {
        var order = TestOrders.Create(TestOrders.Zone(fee: 800m, freeFrom: 6000m));
        order.AddLine(6000m);
        _discounts.ApplyCode(order, "PIZZA10"); // 6000 - 600 = 5400 < 6000, but delivery stays free

        var price = _pricing.Calculate(order);

        Assert.Equal(new OrderPriceBreakdown(6000m, 600m, 0m, 5400m), price);
    }

    [Fact]
    public void ZoneWithoutThreshold_AlwaysCharges()
    {
        var order = TestOrders.Create(TestOrders.Zone(fee: 800m, freeFrom: null));
        order.AddLine(100_000m);

        Assert.Equal(800m, _pricing.Calculate(order).DeliveryFee);
    }

    [Theory]
    [InlineData("PIZZA10")]
    [InlineData("HUGE")]
    public void ApplyTwice_SameOrOtherCode_Throws(string secondCode)
    {
        var order = TestOrders.Create();
        order.AddLine(6000m);
        _discounts.ApplyCode(order, "PIZZA10");

        var ex = Assert.Throws<DiscountException>(() => _discounts.ApplyCode(order, secondCode));

        Assert.Contains("Бір тапсырысқа тек бір жеңілдік", ex.Message);
        Assert.Equal("PIZZA10", order.AppliedDiscountCode);
        Assert.Equal(600m, _pricing.Calculate(order).Discount);
    }

    [Fact]
    public void Discount_NeverExceedsSubtotal_TotalNeverNegative()
    {
        var order = TestOrders.Create();
        order.AddLine(2000m);
        _discounts.ApplyCode(order, "HUGE");

        var price = _pricing.Calculate(order);

        Assert.Equal(new OrderPriceBreakdown(2000m, 2000m, 800m, 800m), price);
    }

    [Fact]
    public void NegativeRuleResult_IsTreatedAsZero()
    {
        var order = TestOrders.Create();
        order.AddLine(2000m);
        _discounts.ApplyCode(order, "NEGATIVE");

        var price = _pricing.Calculate(order);

        Assert.Equal(0m, price.Discount);
        Assert.Equal(2800m, price.Total);
    }

    [Theory]
    [InlineData(5555, 556)]   // 555.5 -> 556 (away from zero)
    [InlineData(5554, 555)]   // 555.4 -> 555
    [InlineData(5545, 555)]   // 554.5 -> 555, not banker's 554
    public void Discount_IsRoundedAwayFromZero(int subtotal, int expectedDiscount)
    {
        var order = TestOrders.Create();
        order.AddLine(subtotal);
        _discounts.ApplyCode(order, "PIZZA10");

        Assert.Equal(expectedDiscount, _pricing.Calculate(order).Discount);
    }

    [Fact]
    public void FractionalPrices_AreRoundedToWholeTenge()
    {
        var order = TestOrders.Create();
        order.AddLine(1000.5m); // subtotal 1000.5 -> 1001

        var price = _pricing.Calculate(order);

        Assert.Equal(1001m, price.Subtotal);
        Assert.Equal(1801m, price.Total);
    }

    [Fact]
    public void EmptyOrder_TotalIsZero_AndCannotBeConfirmed()
    {
        var order = TestOrders.Create();

        Assert.Equal(new OrderPriceBreakdown(0m, 0m, 0m, 0m), _pricing.Calculate(order));
        Assert.Throws<EmptyOrderException>(order.EnsureCanBeConfirmed);
    }

    [Fact]
    public void NonEmptyOrder_CanBeConfirmed()
    {
        var order = TestOrders.Create();
        order.AddLine(2000m);

        order.EnsureCanBeConfirmed();
    }
}
