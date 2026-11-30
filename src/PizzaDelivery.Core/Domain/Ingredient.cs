using System.Globalization;

namespace PizzaDelivery.Core.Domain;

public enum IngredientUnit
{
    Gram,
    Piece,
}

public sealed record Ingredient(string Id, string Name, IngredientUnit Unit)
{
    public string Id { get; } = Guard.NotBlank(Id, nameof(Id));
    public string Name { get; } = Guard.NotBlank(Name, nameof(Name));

    public IngredientUnit Unit { get; } = Enum.IsDefined(Unit)
        ? Unit
        : throw new ArgumentOutOfRangeException(nameof(Unit), Unit, "Белгісіз өлшем бірлігі.");
}

/// <summary>One ingredient that is short: how much is needed and how much is in stock.</summary>
public sealed record IngredientShortage(string IngredientId, string Name, IngredientUnit Unit, decimal Required, decimal Available)
{
    public decimal Missing => Required - Available;

    /// <summary>"ірімшік (қажет 380 г, бар 300 г)".</summary>
    public string Describe() =>
        $"{Name} (қажет {Format(Required)} {Unit.ToKazakh()}, бар {Format(Available)} {Unit.ToKazakh()})";

    private static string Format(decimal value) => value.ToString("0.##", CultureInfo.InvariantCulture);
}
