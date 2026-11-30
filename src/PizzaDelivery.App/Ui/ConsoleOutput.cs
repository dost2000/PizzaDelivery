using PizzaDelivery.Core.Exceptions;
using PizzaDelivery.Infrastructure;

namespace PizzaDelivery.App.Ui;

internal static class ConsoleOutput
{
    /// <summary>4500 → "4 500 ₸".</summary>
    public static string Money(decimal amount) => DisplayFormat.Money(amount);

    public static void Header(string title)
    {
        Console.WriteLine();
        WriteColored($"═══ {title} ═══", ConsoleColor.Cyan);
    }

    public static void Success(string message) => WriteColored(message, ConsoleColor.Green);

    public static void Error(string message) => WriteColored(message, ConsoleColor.Red);

    public static void Info(string message) => WriteColored(message, ConsoleColor.Yellow);

    public static void Muted(string message) => WriteColored(message, ConsoleColor.DarkGray);

    public static void Log(string message) => WriteColored(message, ConsoleColor.DarkCyan);

    public static void Table(IReadOnlyList<string> headers, IEnumerable<IReadOnlyList<string>> rows, params int[] rightAligned)
    {
        var data = rows.ToList();
        var widths = headers
            .Select((h, i) => Math.Max(h.Length, data.Select(r => r[i].Length).DefaultIfEmpty(0).Max()))
            .ToArray();

        string Format(IReadOnlyList<string> cells) => "  " + string.Join("  ", cells.Select((c, i) =>
            rightAligned.Contains(i) ? c.PadLeft(widths[i]) : c.PadRight(widths[i])));

        WriteColored(Format(headers), ConsoleColor.Gray);
        Console.WriteLine("  " + new string('─', widths.Sum() + 2 * (widths.Length - 1)));
        foreach (var row in data)
        {
            Console.WriteLine(Format(row));
        }
    }

    /// <summary>
    /// Runs one operator action. Business and input errors are shown in red; the app keeps running.
    /// </summary>
    public static void Safe(Action action)
    {
        try
        {
            action();
        }
        catch (InputClosedException)
        {
            throw; // end of input: let the main menu exit
        }
        catch (DomainException ex)
        {
            Error(ex.Message);
        }
        catch (ArgumentException ex)
        {
            Error(Describe(ex));
        }
        catch (InvalidOperationException ex)
        {
            Error(ex.Message);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Error($"Деректерді сақтау мүмкін болмады: {ex.Message}");
        }
        catch (Exception ex)
        {
            Error($"Күтпеген қате: {ex.Message}");
        }
    }

    /// <summary>Removes " (Parameter 'x')" and "Actual value was …" that .NET appends to argument exceptions.</summary>
    public static string Describe(Exception ex) => DisplayFormat.ErrorText(ex);

    private static void WriteColored(string message, ConsoleColor color)
    {
        var previous = Console.ForegroundColor;
        Console.ForegroundColor = color;
        Console.WriteLine(message);
        Console.ForegroundColor = previous;
    }
}
