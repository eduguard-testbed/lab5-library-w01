using Library.Models;
using Library.Services;

namespace Library.UI;

// Пункт меню 1: керування каталогом книг
public class BooksMenu
{
    private readonly ILibraryService _service;

    public BooksMenu(ILibraryService service) => _service = service;

    public void Run()
    {
        while (true)
        {
            MenuHelper.PrintHeader("Книги");
            Console.WriteLine("1. Переглянути всі книги");
            Console.WriteLine("2. Додати книгу");
            Console.WriteLine("3. Редагувати книгу");
            Console.WriteLine("4. Видалити книгу");
            Console.WriteLine("0. Назад");
            Console.Write("> ");

            var choice = Console.ReadLine()?.Trim();
            if (choice == "0")
            {
                return;
            }

            Action? action = choice switch
            {
                "1" => ListBooks,
                "2" => () => MenuHelper.ExecuteSafely(AddBook),
                "3" => () => MenuHelper.ExecuteSafely(EditBook),
                "4" => () => MenuHelper.ExecuteSafely(RemoveBook),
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

    private void ListBooks()
    {
        var books = _service.GetAllBooks();
        if (books.Count == 0)
        {
            MenuHelper.PrintInfo("Каталог книг порожній.");
            return;
        }

        Console.WriteLine();
        foreach (var book in books)
        {
            var available = _service.GetAvailableCopies(book.Isbn);
            Console.WriteLine($"{book} | Доступно: {available}/{book.Copies}");
        }
    }

    private void AddBook()
    {
        var isbn = MenuHelper.ReadRequiredString("ISBN");
        var title = MenuHelper.ReadRequiredString("Назва");
        var author = MenuHelper.ReadRequiredString("Автор");
        var year = MenuHelper.ReadInt("Рік видання", 1450, DateTime.Now.Year + 1);
        var genre = MenuHelper.ReadRequiredString("Жанр");
        var copies = MenuHelper.ReadInt("Кількість примірників", 0);

        _service.AddBook(new Book
        {
            Isbn = isbn,
            Title = title,
            Author = author,
            Year = year,
            Genre = genre,
            Copies = copies
        });

        MenuHelper.PrintSuccess("Книгу успішно додано.");
    }

    private void EditBook()
    {
        var isbn = MenuHelper.ReadRequiredString("Введіть ISBN книги для редагування");
        var existing = _service.GetBookByIsbn(isbn);
        if (existing is null)
        {
            MenuHelper.PrintError($"Книгу з ISBN {isbn} не знайдено.");
            return;
        }

        MenuHelper.PrintInfo("Натисніть Enter, щоб залишити поточне значення.");
        var updated = new Book
        {
            Isbn = existing.Isbn,
            Title = MenuHelper.ReadStringOrDefault("Назва", existing.Title),
            Author = MenuHelper.ReadStringOrDefault("Автор", existing.Author),
            Year = MenuHelper.ReadIntOrDefault("Рік видання", existing.Year, 1450, DateTime.Now.Year + 1),
            Genre = MenuHelper.ReadStringOrDefault("Жанр", existing.Genre),
            Copies = MenuHelper.ReadIntOrDefault("Кількість примірників", existing.Copies, 0)
        };

        _service.UpdateBook(updated);
        MenuHelper.PrintSuccess("Дані книги оновлено.");
    }

    private void RemoveBook()
    {
        var isbn = MenuHelper.ReadRequiredString("Введіть ISBN книги для видалення");
        var existing = _service.GetBookByIsbn(isbn);
        if (existing is null)
        {
            MenuHelper.PrintError($"Книгу з ISBN {isbn} не знайдено.");
            return;
        }

        if (!MenuHelper.Confirm($"Видалити книгу \"{existing.Title}\"?"))
        {
            MenuHelper.PrintInfo("Видалення скасовано.");
            return;
        }

        _service.RemoveBook(isbn);
        MenuHelper.PrintSuccess("Книгу видалено.");
    }
}

// Пункт меню 2: керування читачами
public class ReadersMenu
{
    private readonly ILibraryService _service;

    public ReadersMenu(ILibraryService service) => _service = service;

    public void Run()
    {
        while (true)
        {
            MenuHelper.PrintHeader("Читачі");
            Console.WriteLine("1. Переглянути всіх читачів");
            Console.WriteLine("2. Додати читача");
            Console.WriteLine("3. Редагувати читача");
            Console.WriteLine("4. Видалити читача");
            Console.WriteLine("0. Назад");
            Console.Write("> ");

            var choice = Console.ReadLine()?.Trim();
            if (choice == "0")
            {
                return;
            }

            Action? action = choice switch
            {
                "1" => ListReaders,
                "2" => () => MenuHelper.ExecuteSafely(AddReader),
                "3" => () => MenuHelper.ExecuteSafely(EditReader),
                "4" => () => MenuHelper.ExecuteSafely(RemoveReader),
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

    private void ListReaders()
    {
        var readers = _service.GetAllReaders();
        if (readers.Count == 0)
        {
            MenuHelper.PrintInfo("Список читачів порожній.");
            return;
        }

        Console.WriteLine();
        foreach (var reader in readers)
        {
            var activeLoans = _service.GetActiveLoanCountForReader(reader.CardNumber);
            Console.WriteLine($"{reader} | На руках: {activeLoans}/{LibraryService.MaxActiveLoansPerReader}");
        }
    }

    private void AddReader()
    {
        var cardNumber = MenuHelper.ReadInt("Номер читацького квитка", 1);
        var fullName = MenuHelper.ReadRequiredString("ПІБ");
        var phone = MenuHelper.ReadRequiredString("Телефон");

        _service.AddReader(new Reader
        {
            CardNumber = cardNumber,
            FullName = fullName,
            Phone = phone,
            RegisteredAt = DateTime.Today
        });

        MenuHelper.PrintSuccess("Читача зареєстровано.");
    }

    private void EditReader()
    {
        var cardNumber = MenuHelper.ReadInt("Введіть номер квитка для редагування", 1);
        var existing = _service.GetReaderByCard(cardNumber);
        if (existing is null)
        {
            MenuHelper.PrintError($"Читача з квитком №{cardNumber} не знайдено.");
            return;
        }

        MenuHelper.PrintInfo("Натисніть Enter, щоб залишити поточне значення.");
        var updated = new Reader
        {
            CardNumber = existing.CardNumber,
            FullName = MenuHelper.ReadStringOrDefault("ПІБ", existing.FullName),
            Phone = MenuHelper.ReadStringOrDefault("Телефон", existing.Phone),
            RegisteredAt = existing.RegisteredAt
        };

        _service.UpdateReader(updated);
        MenuHelper.PrintSuccess("Дані читача оновлено.");
    }

    private void RemoveReader()
    {
        var cardNumber = MenuHelper.ReadInt("Введіть номер квитка для видалення", 1);
        var existing = _service.GetReaderByCard(cardNumber);
        if (existing is null)
        {
            MenuHelper.PrintError($"Читача з квитком №{cardNumber} не знайдено.");
            return;
        }

        if (!MenuHelper.Confirm($"Видалити читача {existing.FullName}?"))
        {
            MenuHelper.PrintInfo("Видалення скасовано.");
            return;
        }

        _service.RemoveReader(cardNumber);
        MenuHelper.PrintSuccess("Читача видалено.");
    }
}
