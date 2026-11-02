using System.Text;
using Library.Services;
using Library.Storage;
using Library.UI;

namespace Library;

public static class Program
{
    public static void Main()
    {
        Console.OutputEncoding = Encoding.UTF8;
        Console.InputEncoding = Encoding.UTF8;

        ILibraryService service;
        try
        {
            IRepository repository = new JsonRepository();
            service = new LibraryService(repository);
        }
        catch (Exception ex)
        {
            MenuHelper.PrintError($"Не вдалося завантажити дані бібліотеки: {ex.Message}");
            return;
        }

        var booksMenu = new BooksMenu(service);
        var readersMenu = new ReadersMenu(service);
        var loansMenu = new LoansMenu(service);
        var searchMenu = new SearchMenu(service);
        var statisticsMenu = new StatisticsMenu(service);

        while (true)
        {
            MenuHelper.PrintHeader("Головне меню бібліотеки");
            Console.WriteLine("1. Книги");
            Console.WriteLine("2. Читачі");
            Console.WriteLine("3. Видача й повернення");
            Console.WriteLine("4. Пошук");
            Console.WriteLine("5. Статистика");
            Console.WriteLine("0. Вихід");
            Console.Write("> ");

            var choice = Console.ReadLine()?.Trim();
            if (choice == "0")
            {
                MenuHelper.PrintInfo("До побачення!");
                break;
            }

            Action? handler = choice switch
            {
                "1" => booksMenu.Run,
                "2" => readersMenu.Run,
                "3" => loansMenu.Run,
                "4" => searchMenu.Run,
                "5" => statisticsMenu.Run,
                _ => null
            };

            if (handler is null)
            {
                MenuHelper.PrintError("Невірний пункт меню. Оберіть число від 0 до 5.");
                continue;
            }

            handler();
        }
    }
}
