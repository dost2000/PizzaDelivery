using PizzaDelivery.Core.Discounts;
using PizzaDelivery.Core.Domain;
using PizzaDelivery.Core.Exceptions;

namespace PizzaDelivery.Core.Services;

public sealed class DiscountService(DiscountRuleCatalog rules)
{
    public const string UnknownCodeMessage = "Мұндай промокод жоқ.";
    public const string ConditionNotMetMessage = "Тапсырыс бұл жеңілдіктің шартына сай келмейді.";

    private readonly DiscountRuleCatalog _rules = rules ?? throw new ArgumentNullException(nameof(rules));

    /// <summary>
    /// Checks, in order: order is New (OrderLockedException), no code yet, code exists,
    /// condition met at this moment (DiscountException for the last three).
    /// </summary>
    public void ApplyCode(Order order, string code)
    {
        ArgumentNullException.ThrowIfNull(order);
        order.EnsureEditable();

        var displayCode = code?.Trim() ?? string.Empty;
        if (order.AppliedDiscountCode is not null)
        {
            throw new DiscountException(displayCode, Order.OneDiscountPerOrderMessage);
        }

        if (!_rules.TryGet(displayCode, out var rule))
        {
            throw new DiscountException(displayCode, UnknownCodeMessage);
        }

        if (!rule.IsApplicable(order, order.Subtotal))
        {
            throw new DiscountException(rule.Code, ConditionNotMetMessage);
        }

        order.SetDiscountCode(rule.Code);
    }

    /// <summary>Removes the code; allowed only in New. Returns false if there was no code.</summary>
    public bool RemoveCode(Order order)
    {
        ArgumentNullException.ThrowIfNull(order);
        return order.ClearDiscountCode();
    }
}
