using PizzaDelivery.Core.Domain;

namespace PizzaDelivery.Core.Discounts;

/// <summary>PIZZA10: 10% off the positions when Subtotal &gt;= 5000.</summary>
public sealed class Percent10Rule : IDiscountRule
{
    public const decimal MinimumSubtotal = 5000m;
    public const decimal Rate = 0.10m;

    public string Code => "PIZZA10";

    public bool IsApplicable(Order order, decimal subtotal) => subtotal >= MinimumSubtotal;

    public decimal Calculate(decimal subtotal) => subtotal * Rate;
}
