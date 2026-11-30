namespace PizzaDelivery.Core.Domain;

/// <summary>Kazakh names for enums, used in exception messages and UI.</summary>
public static class DisplayNames
{
    public static string ToKazakh(this OrderStatus status) => status switch
    {
        OrderStatus.New => "Жаңа",
        OrderStatus.Preparing => "Дайындалуда",
        OrderStatus.OnTheWay => "Жолда",
        OrderStatus.Delivered => "Жеткізілді",
        OrderStatus.Cancelled => "Жойылды",
        _ => status.ToString(),
    };

    public static string ToKazakh(this PizzaSize size) => size switch
    {
        PizzaSize.Small => "Кіші",
        PizzaSize.Medium => "Орта",
        PizzaSize.Large => "Үлкен",
        _ => size.ToString(),
    };

    public static string ToKazakh(this IngredientUnit unit) => unit switch
    {
        IngredientUnit.Gram => "г",
        IngredientUnit.Piece => "дана",
        _ => unit.ToString(),
    };
}
