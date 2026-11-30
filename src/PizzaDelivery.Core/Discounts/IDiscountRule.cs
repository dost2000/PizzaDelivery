using PizzaDelivery.Core.Domain;

namespace PizzaDelivery.Core.Discounts;

public interface IDiscountRule
{
    string Code { get; }

    bool IsApplicable(Order order, decimal subtotal);

    /// <summary>Raw discount amount. PricingService rounds it and caps it at the subtotal.</summary>
    decimal Calculate(decimal subtotal);
}
