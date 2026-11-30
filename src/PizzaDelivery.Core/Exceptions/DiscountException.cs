namespace PizzaDelivery.Core.Exceptions;

/// <summary>Promo code cannot be applied: unknown code, condition not met, or a code is already applied.</summary>
public sealed class DiscountException(string code, string reason)
    : DomainException($"«{code}» промокодын қолдану мүмкін емес. {reason}")
{
    public string Code { get; } = code;
    public string Reason { get; } = reason;
}
