using Library.Models;
using Library.Services;

namespace Library.UI;

// Пункт меню 3: видача та повернення книг
public class LoansMenu
{
    private readonly ILibraryService _service;

    public LoansMenu(ILibraryService service) => _service = service;

    public void Run()
    {
        while (true)
        {
            MenuHelper.PrintHeader("Видача й повернення");
            Console.WriteLine("1. Активні видачі");
            Console.WriteLine("2. Історія всіх видач");
            Console.WriteLine("3. Видати книгу");
            Console.WriteLine("4. Повернути книгу");
            Console.WriteLine("0. Назад");
            Console.Write("> ");

            var choice = Console.ReadLine()?.Trim();
            if (choice == "0")
            {
                return;
            }

            Action? action = choice switch
            {
                "1" => () => PrintLoans(_service.GetActiveLoans(), "Активних видач немає."),
                "2" => () => PrintLoans(_service.GetAllLoans(), "Історія видач порожня."),
                "3" => () => MenuHelper.ExecuteSafely(IssueBook),
                "4" => () => MenuHelper.ExecuteSafely(ReturnBook),
                _ => null
            };

            if (action is null)
            {
                MenuHelper.PrintError("Невірний пункт меню. Оберіть число від 0 до 4.");
                continue;
            }

            action();
        }
    }

    private void PrintLoans(IReadOnlyList<Loan> loans, string emptyMessage)
    {
        if (loans.Count == 0)
        {
            MenuHelper.PrintInfo(emptyMessage);
            return;
        }

        var now = DateTime.Today;
        Console.WriteLine();
        foreach (var loan in loans)
        {
            var bookTitle = _service.GetBookByIsbn(loan.Isbn)?.Title ?? loan.Isbn;
            var readerName = _service.GetReaderByCard(loan.CardNumber)?.FullName ?? $"Квиток №{loan.CardNumber}";

            string status;
            if (loan.IsReturned)
            {
                var fine = loan.CalculateFine(loan.ReturnedAt!.Value);
                status = fine > 0
                    ? $"Повернуто {loan.ReturnedAt:dd.MM.yyyy} (штраф {fine:0.00} грн)"
                    : $"Повернуто {loan.ReturnedAt:dd.MM.yyyy}";
            }
            else
            {
                var overdueDays = loan.GetOverdueDays(now);
                status = overdueDays > 0
                    ? $"ПРОСТРОЧЕНО на {overdueDays} дн. (штраф {loan.CalculateFine(now):0.00} грн)"
                    : $"До повернення: {loan.DueAt:dd.MM.yyyy}";
            }

            Console.WriteLine($"ID #{loan.Id} | \"{bookTitle}\" -> {readerName} | Видано: {loan.IssuedAt:dd.MM.yyyy} | {status}");
        }
    }

    private void IssueBook()
    {
        var isbn = MenuHelper.ReadRequiredString("ISBN книги");
        var cardNumber = MenuHelper.ReadInt("Номер квитка читача", 1);

        var loan = _service.IssueBook(isbn, cardNumber, DateTime.Today);
        MenuHelper.PrintSuccess($"Книгу видано (ID видачі #{loan.Id}). Термін повернення: {loan.DueAt:dd.MM.yyyy}.");
    }

    private void ReturnBook()
    {
        var active = _service.GetActiveLoans();
        if (active.Count == 0)
        {
            MenuHelper.PrintInfo("Немає активних видач для повернення.");
            return;
        }

        PrintLoans(active, "");
        Console.WriteLine();
        var loanId = MenuHelper.ReadInt("Введіть ID видачі для повернення", 1);

        var fine = _service.ReturnBook(loanId, DateTime.Today);
        if (fine > 0)
        {
            MenuHelper.PrintInfo($"Книгу повернуто із простроченням. Нараховано штраф: {fine:0.00} грн.");
        }
        else
        {
            MenuHelper.PrintSuccess("Книгу повернуто вчасно без штрафу.");
        }
    }
}

// Пункт меню 4: пошук та сортування книг
public class SearchMenu
{
    private readonly ILibraryService _service;

    public SearchMenu(ILibraryService service) => _service = service;

    public void Run()
    {
        MenuHelper.PrintHeader("Пошук книг");
        var text = MenuHelper.ReadOptionalString("Частина назви або автора");
        var year = MenuHelper.ReadOptionalInt("Рік видання", 1450, DateTime.Now.Year + 1);
        var genre = MenuHelper.ReadOptionalString("Жанр");

        Console.WriteLine("Сортування: 1 — за назвою, 2 — за автором, 3 — за роком");
        Console.Write("Оберіть сортування [1]: ");
        var sortInput = Console.ReadLine()?.Trim();
        var sortBy = sortInput switch
        {
            "2" => "author",
            "3" => "year",
            _ => "title"
        };

        var results = _service.SearchBooks(text, year, genre, sortBy);
        if (results.Count == 0)
        {
            MenuHelper.PrintInfo("За вашим запитом книг не знайдено.");
            return;
        }

        Console.WriteLine();
        MenuHelper.PrintInfo($"Знайдено книг: {results.Count}");
        foreach (var book in results)
        {
            var available = _service.GetAvailableCopies(book.Isbn);
            Console.WriteLine($"{book} | Доступно: {available}/{book.Copies}");
        }
    }
}

// Пункт меню 5: статистика бібліотеки
public class StatisticsMenu
{
    private readonly ILibraryService _service;

    public StatisticsMenu(ILibraryService service) => _service = service;

    public void Run()
    {
        MenuHelper.PrintHeader("Статистика бібліотеки");
        var year = MenuHelper.ReadIntOrDefault("Рік для помісячної статистики", DateTime.Today.Year, 2000, DateTime.Today.Year + 1);
        var stats = _service.GetStatistics(year, DateTime.Today);

        Console.WriteLine("\n--- 5 найпопулярніших книг ---");
        if (stats.TopBooks.Count == 0)
        {
            Console.WriteLine("Даних про видачі ще немає.");
        }
        else
        {
            for (var i = 0; i < stats.TopBooks.Count; i++)
            {
                var b = stats.TopBooks[i];
                Console.WriteLine($"{i + 1}. \"{b.Title}\" ({b.Author}) — видач: {b.LoanCount}");
            }
        }

        Console.WriteLine("\n--- Читачі з простроченими книгами ---");
        if (stats.OverdueReaders.Count == 0)
        {
            Console.WriteLine("Боржників немає.");
        }
        else
        {
            foreach (var r in stats.OverdueReaders)
            {
                Console.WriteLine($"№{r.CardNumber} {r.FullName} ({r.Phone}) — прострочено книг: {r.OverdueCount}, штраф: {r.TotalFine:0.00} грн");
            }
        }

        Console.WriteLine($"\n--- Середня тривалість видачі ---\n{stats.AverageLoanDays:F1} дн.");

        Console.WriteLine($"\n--- Кількість видач за місяцями ({year} рік) ---");
        foreach (var item in stats.MonthlyLoans)
        {
            Console.WriteLine($"{GetMonthName(item.Month),-10}: {item.LoanCount}");
        }
    }

    private static string GetMonthName(int month) => month switch
    {
        1 => "Січень",
        2 => "Лютий",
        3 => "Березень",
        4 => "Квітень",
        5 => "Травень",
        6 => "Червень",
        7 => "Липень",
        8 => "Серпень",
        9 => "Вересень",
        10 => "Жовтень",
        11 => "Листопад",
        12 => "Грудень",
        _ => month.ToString()
    };
}
