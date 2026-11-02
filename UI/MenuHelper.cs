namespace Library.UI;

// Допоміжні методи для безпечного введення та оформлення консольного меню
public static class MenuHelper
{
    public static void PrintHeader(string title)
    {
        Console.WriteLine();
        Console.WriteLine($"=== {title} ===");
    }

    public static void PrintSuccess(string message)
    {
        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine($"[OK] {message}");
        Console.ResetColor();
    }

    public static void PrintError(string message)
    {
        Console.ForegroundColor = ConsoleColor.Red;
        Console.WriteLine($"[Помилка] {message}");
        Console.ResetColor();
    }

    public static void PrintInfo(string message)
    {
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine(message);
        Console.ResetColor();
    }

    public static string ReadRequiredString(string prompt)
    {
        while (true)
        {
            Console.Write($"{prompt}: ");
            var input = Console.ReadLine()?.Trim();
            if (!string.IsNullOrWhiteSpace(input))
            {
                return input;
            }

            PrintError("Поле не може бути порожнім. Спробуйте ще раз.");
        }
    }

    public static string? ReadOptionalString(string prompt)
    {
        Console.Write($"{prompt} (Enter — пропустити): ");
        var input = Console.ReadLine()?.Trim();
        return string.IsNullOrWhiteSpace(input) ? null : input;
    }

    public static string ReadStringOrDefault(string prompt, string currentValue)
    {
        Console.Write($"{prompt} [{currentValue}]: ");
        var input = Console.ReadLine()?.Trim();
        return string.IsNullOrWhiteSpace(input) ? currentValue : input;
    }

    public static int ReadInt(string prompt, int? min = null, int? max = null)
    {
        while (true)
        {
            Console.Write($"{prompt}: ");
            var input = Console.ReadLine()?.Trim();
            if (int.TryParse(input, out var value) && IsInRange(value, min, max))
            {
                return value;
            }

            PrintError(FormatRangeError(min, max));
        }
    }

    public static int? ReadOptionalInt(string prompt, int? min = null, int? max = null)
    {
        while (true)
        {
            Console.Write($"{prompt} (Enter — пропустити): ");
            var input = Console.ReadLine()?.Trim();
            if (string.IsNullOrWhiteSpace(input))
            {
                return null;
            }

            if (int.TryParse(input, out var value) && IsInRange(value, min, max))
            {
                return value;
            }

            PrintError(FormatRangeError(min, max));
        }
    }

    public static int ReadIntOrDefault(string prompt, int currentValue, int? min = null, int? max = null)
    {
        while (true)
        {
            Console.Write($"{prompt} [{currentValue}]: ");
            var input = Console.ReadLine()?.Trim();
            if (string.IsNullOrWhiteSpace(input))
            {
                return currentValue;
            }

            if (int.TryParse(input, out var value) && IsInRange(value, min, max))
            {
                return value;
            }

            PrintError(FormatRangeError(min, max));
        }
    }

    public static bool Confirm(string prompt)
    {
        Console.Write($"{prompt} (т/н): ");
        var input = Console.ReadLine()?.Trim().ToLowerInvariant();
        return input is "т" or "так" or "y" or "yes";
    }

    public static void ExecuteSafely(Action action)
    {
        try
        {
            action();
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or KeyNotFoundException or IOException)
        {
            PrintError(ex.Message);
        }
    }

    private static bool IsInRange(int value, int? min, int? max) =>
        (!min.HasValue || value >= min.Value) && (!max.HasValue || value <= max.Value);

    private static string FormatRangeError(int? min, int? max) => (min, max) switch
    {
        (not null, not null) => $"Введіть ціле число від {min} до {max}.",
        (not null, null) => $"Введіть ціле число не менше {min}.",
        (null, not null) => $"Введіть ціле число не більше {max}.",
        _ => "Введіть коректне ціле число."
    };
}
