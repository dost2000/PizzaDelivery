using System.Globalization;

namespace PizzaDelivery.Infrastructure;

/// <summary>Formatting shared by the console and web UIs.</summary>
public static class DisplayFormat
{
    private static readonly NumberFormatInfo MoneyFormat = new()
    {
        NumberGroupSeparator = " ",
        NumberDecimalSeparator = ",",
    };

    /// <summary>4500 → "4 500 ₸".</summary>
    public static string Money(decimal amount) => amount.ToString("#,0.##", MoneyFormat) + " ₸";

    /// <summary>Plain amount without the currency sign: 4500 → "4 500", 0,7 → "0,7".</summary>
    public static string Amount(decimal amount) => amount.ToString("#,0.###", MoneyFormat);

    /// <summary>3.2 → "3,2 км".</summary>
    public static string Km(decimal distanceKm) => distanceKm.ToString("0.#", MoneyFormat) + " км";

    /// <summary>540 → "540 г"; null → "—".</summary>
    public static string Grams(int? grams) => grams is { } g ? g.ToString("#,0", MoneyFormat) + " г" : "—";

    /// <summary>
    /// The exception message for the operator: removes " (Parameter 'x')" and "Actual value was …"
    /// that .NET appends to argument exceptions.
    /// </summary>
    public static string ErrorText(Exception ex)
    {
        ArgumentNullException.ThrowIfNull(ex);
        var message = ex is ArgumentException { ParamName: { } name }
            ? ex.Message.Replace($" (Parameter '{name}')", string.Empty)
            : ex.Message;
        var lineBreak = message.IndexOfAny(['\r', '\n']);
        return lineBreak >= 0 ? message[..lineBreak] : message;
    }
}
