namespace PizzaDelivery.Core.Domain;

/// <summary>Constructor argument checks with Kazakh messages.</summary>
internal static class Guard
{
    public static string NotBlank(string? value, string paramName) =>
        string.IsNullOrWhiteSpace(value)
            ? throw new ArgumentException("Мән бос болмауы тиіс.", paramName)
            : value.Trim();

    public static decimal NonNegativePrice(decimal value, string paramName) =>
        value < 0m
            ? throw new ArgumentOutOfRangeException(paramName, value, "Баға теріс болмауы тиіс.")
            : value;

    public static decimal NonNegativeAmount(decimal value, string paramName) =>
        value < 0m
            ? throw new ArgumentOutOfRangeException(paramName, value, "Мөлшер теріс болмауы тиіс.")
            : value;

    public static decimal Positive(decimal value, string paramName) =>
        value <= 0m
            ? throw new ArgumentOutOfRangeException(paramName, value, "Мән 0-ден үлкен болуы тиіс.")
            : value;

    public static int Positive(int value, string paramName) =>
        value <= 0
            ? throw new ArgumentOutOfRangeException(paramName, value, "Мән 0-ден үлкен болуы тиіс.")
            : value;
}
