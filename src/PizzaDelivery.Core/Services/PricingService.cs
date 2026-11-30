using PizzaDelivery.Core.Discounts;
using PizzaDelivery.Core.Domain;
using PizzaDelivery.Core.Exceptions;

namespace PizzaDelivery.Core.Services;

public sealed record OrderPriceBreakdown(decimal Subtotal, decimal Discount, decimal DeliveryFee, decimal Total);

/// <summary>
/// Calculates order prices. Nothing is stored: every call recalculates from the lines,
/// so the discount disappears if the subtotal drops below the rule's threshold.
/// </summary>
public sealed class PricingService(DiscountRuleCatalog rules)
{
    private readonly DiscountRuleCatalog _rules = rules ?? throw new ArgumentNullException(nameof(rules));

    public OrderPriceBreakdown Calculate(Order order)
    {
        ArgumentNullException.ThrowIfNull(order);

        // An empty order has nothing to deliver: no fee, total is 0. It also cannot be confirmed.
        if (order.Lines.Count == 0)
        {
            return new OrderPriceBreakdown(0m, 0m, 0m, 0m);
        }

        var subtotal = Round(order.Lines.Sum(l => l.LineTotal));
        var discount = CalculateDiscount(order, subtotal);
        var deliveryFee = Round(order.ZoneSnapshot.GetFee(subtotal));
        var total = Math.Max(0m, subtotal - discount) + deliveryFee;

        return new OrderPriceBreakdown(subtotal, discount, deliveryFee, total);
    }

    private decimal CalculateDiscount(Order order, decimal subtotal)
    {
        if (order.AppliedDiscountCode is not { } code)
        {
            return 0m;
        }

        if (!_rules.TryGet(code, out var rule))
        {
            throw new DiscountException(code, DiscountService.UnknownCodeMessage);
        }

        if (!rule.IsApplicable(order, subtotal))
        {
            return 0m;
        }

        // Never negative, never more than the subtotal.
        return Math.Clamp(Round(rule.Calculate(subtotal)), 0m, subtotal);
    }

    private static decimal Round(decimal value) => Math.Round(value, 0, MidpointRounding.AwayFromZero);
}
