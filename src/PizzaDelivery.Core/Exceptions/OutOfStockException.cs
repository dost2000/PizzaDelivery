using PizzaDelivery.Core.Domain;

namespace PizzaDelivery.Core.Exceptions;

/// <summary>Not enough ingredients in stock to prepare the order.</summary>
public sealed class OutOfStockException : DomainException
{
    public OutOfStockException(IReadOnlyList<IngredientShortage> shortages)
        : base("Қойма жеткіліксіз: " + string.Join(", ", shortages.Select(s => s.Describe())) + ".")
    {
        Shortages = shortages;
    }

    public IReadOnlyList<IngredientShortage> Shortages { get; }
}
