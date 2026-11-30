using System.Globalization;

namespace PizzaDelivery.App.Ui;

/// <summary>Thrown when standard input is closed (Ctrl+Z, end of a redirected file).</summary>
internal sealed class InputClosedException() : Exception("Енгізу ағыны жабылды.");

/// <summary>Reads and validates operator input; asks again until the value is valid.</summary>
internal static class ConsoleInput
{
    private static readonly string[] DateFormats = ["dd.MM.yyyy", "d.M.yyyy", "dd.MM.yy", "yyyy-MM-dd"];
    private static readonly string[] Yes = ["и", "иә", "ия", "y", "yes", "д", "да"];
    private static readonly string[] No = ["ж", "жоқ", "n", "no", "н", "нет"];

    public static string ReadLine(string prompt)
    {
        Console.Write(prompt);
        return Console.ReadLine()?.Trim() ?? throw new InputClosedException();
    }

    public static string ReadRequired(string prompt)
    {
        while (true)
        {
            var value = ReadLine(prompt);
            if (value.Length > 0)
            {
                return value;
            }

            ConsoleOutput.Error("Мән бос болмауы тиіс.");
        }
    }

    /// <returns>null for empty input.</returns>
    public static string? ReadOptional(string prompt)
    {
        var value = ReadLine(prompt);
        return value.Length == 0 ? null : value;
    }

    /// <summary>
    /// Integer in [min, max]. For quantities pass min = 1: 0 and negative numbers are asked again.
    /// Empty input returns <paramref name="defaultValue"/> when it is given.
    /// </summary>
    public static int ReadInt(string prompt, int min, int max, int? defaultValue = null)
    {
        while (true)
        {
            var text = ReadLine(prompt);
            if (text.Length == 0 && defaultValue is { } fallback)
            {
                return fallback;
            }

            if (int.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var number)
                && number >= min && number <= max)
            {
                return number;
            }

            ConsoleOutput.Error($"Бүтін сан енгізіңіз ({min}…{max}).");
        }
    }

    /// <summary>Decimal in [min, max]; accepts both "1500,5" and "1500.5", spaces between digits are ignored.</summary>
    public static decimal ReadDecimal(string prompt, decimal min, decimal max)
    {
        while (true)
        {
            var text = ReadLine(prompt).Replace(" ", string.Empty).Replace(',', '.');
            if (decimal.TryParse(text, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,
                    CultureInfo.InvariantCulture, out var number)
                && number >= min && number <= max)
            {
                return number;
            }

            ConsoleOutput.Error($"Сан енгізіңіз ({min}…{max}).");
        }
    }

    /// <summary>Prints numbered options and returns the 0-based index, or null for "0. Артқа".</summary>
    public static int? ReadChoice(string title, IReadOnlyList<string> options, bool allowCancel = true)
    {
        if (options.Count == 0)
        {
            ConsoleOutput.Info("Таңдайтын ештеңе жоқ.");
            return null;
        }

        Console.WriteLine(title);
        for (var i = 0; i < options.Count; i++)
        {
            Console.WriteLine($"  {i + 1}. {options[i]}");
        }

        if (allowCancel)
        {
            Console.WriteLine("  0. Артқа");
        }

        var number = ReadInt("Таңдаңыз: ", allowCancel ? 0 : 1, options.Count);
        return number == 0 ? null : number - 1;
    }

    /// <summary>Numbers separated by commas or spaces; empty input means none. Duplicates are removed.</summary>
    public static IReadOnlyList<int> ReadMultiChoice(string prompt, int count)
    {
        while (true)
        {
            var parts = ReadLine(prompt).Split([',', ' ', ';'], StringSplitOptions.RemoveEmptyEntries);
            var indexes = parts
                .Select(p => int.TryParse(p, out var n) && n >= 1 && n <= count ? n - 1 : -1)
                .ToList();

            if (!indexes.Contains(-1))
            {
                return indexes.Distinct().ToList().AsReadOnly();
            }

            ConsoleOutput.Error($"Тек 1…{count} аралығындағы сандарды үтір арқылы енгізіңіз.");
        }
    }

    public static bool ReadYesNo(string prompt)
    {
        while (true)
        {
            var answer = ReadLine(prompt).ToLowerInvariant();
            if (Yes.Contains(answer))
            {
                return true;
            }

            if (No.Contains(answer))
            {
                return false;
            }

            ConsoleOutput.Error("«и» (иә) немесе «ж» (жоқ) деп жауап беріңіз.");
        }
    }

    /// <summary>Date like 30.11.2026. Empty input returns <paramref name="defaultValue"/> (may be null).</summary>
    public static DateOnly? ReadDate(string prompt, DateOnly? defaultValue)
    {
        while (true)
        {
            var text = ReadLine(prompt);
            if (text.Length == 0)
            {
                return defaultValue;
            }

            if (DateOnly.TryParseExact(text, DateFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
            {
                return date;
            }

            ConsoleOutput.Error("Күнді кк.аа.жжжж түрінде енгізіңіз, мысалы 30.11.2026.");
        }
    }
}
