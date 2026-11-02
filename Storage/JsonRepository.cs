using System.Text.Encodings.Web;
using System.Text.Json;
using Library.Models;

namespace Library.Storage;

// Збереження та завантаження даних бібліотеки у форматі JSON
public class JsonRepository : IRepository
{
    private readonly string _filePath;
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public JsonRepository(string filePath = "library_data.json")
    {
        _filePath = filePath;
    }

    public LibraryData Load()
    {
        if (!File.Exists(_filePath))
        {
            // Якщо файлу ще немає, створюємо початкові вигадані дані для демонстрації
            var seed = CreateSeedData();
            Save(seed);
            return seed;
        }

        var json = File.ReadAllText(_filePath);
        if (string.IsNullOrWhiteSpace(json))
        {
            return new LibraryData();
        }

        var data = JsonSerializer.Deserialize<LibraryData>(json, JsonOptions);
        return data ?? new LibraryData();
    }

    public void Save(LibraryData data)
    {
        var directory = Path.GetDirectoryName(_filePath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var json = JsonSerializer.Serialize(data, JsonOptions);
        File.WriteAllText(_filePath, json);
    }

    // Генерація вигаданих тестових даних
    private static LibraryData CreateSeedData()
    {
        var today = DateTime.Today;
        return new LibraryData
        {
            Books =
            [
                new Book { Isbn = "978-0-00-000001-1", Title = "Алгоритми та структури даних", Author = "Дмитренко А. В.", Year = 2021, Genre = "Інформатика", Copies = 4 },
                new Book { Isbn = "978-0-00-000002-2", Title = "Основи мережевих технологій", Author = "Лисенко О. П.", Year = 2019, Genre = "Інформатика", Copies = 3 },
                new Book { Isbn = "978-0-00-000003-3", Title = "Чистий код на практиці", Author = "Марченко В. І.", Year = 2023, Genre = "Програмування", Copies = 2 },
                new Book { Isbn = "978-0-00-000004-4", Title = "Вступ до баз даних", Author = "Дмитренко А. В.", Year = 2020, Genre = "Інформатика", Copies = 3 },
                new Book { Isbn = "978-0-00-000005-5", Title = "Хроніки старого міста", Author = "Ткачук С. М.", Year = 2018, Genre = "Історія", Copies = 2 },
                new Book { Isbn = "978-0-00-000006-6", Title = "Зоряний навігатор", Author = "Войтович Н. О.", Year = 2022, Genre = "Фантастика", Copies = 3 },
                new Book { Isbn = "978-0-00-000007-7", Title = "Таємниця цифрового архіву", Author = "Войтович Н. О.", Year = 2024, Genre = "Детектив", Copies = 2 }
            ],
            Readers =
            [
                new Reader { CardNumber = 1001, FullName = "Кравченко Богдан Вікторович", Phone = "+380000000001", RegisteredAt = today.AddMonths(-8) },
                new Reader { CardNumber = 1002, FullName = "Мельник Софія Андріївна", Phone = "+380000000002", RegisteredAt = today.AddMonths(-5) },
                new Reader { CardNumber = 1003, FullName = "Сидоренко Артем Денисович", Phone = "+380000000003", RegisteredAt = today.AddMonths(-3) },
                new Reader { CardNumber = 1004, FullName = "Павленко Дарина Юріївна", Phone = "+380000000004", RegisteredAt = today.AddMonths(-1) }
            ],
            Loans =
            [
                new Loan { Id = 1, Isbn = "978-0-00-000001-1", CardNumber = 1001, IssuedAt = today.AddDays(-40), DueAt = today.AddDays(-26), ReturnedAt = today.AddDays(-30) },
                new Loan { Id = 2, Isbn = "978-0-00-000003-3", CardNumber = 1002, IssuedAt = today.AddDays(-35), DueAt = today.AddDays(-21), ReturnedAt = today.AddDays(-23) },
                new Loan { Id = 3, Isbn = "978-0-00-000001-1", CardNumber = 1002, IssuedAt = today.AddDays(-25), DueAt = today.AddDays(-11), ReturnedAt = today.AddDays(-14) },
                new Loan { Id = 4, Isbn = "978-0-00-000006-6", CardNumber = 1003, IssuedAt = today.AddDays(-20), DueAt = today.AddDays(-6), ReturnedAt = null },
                new Loan { Id = 5, Isbn = "978-0-00-000002-2", CardNumber = 1001, IssuedAt = today.AddDays(-5), DueAt = today.AddDays(9), ReturnedAt = null },
                new Loan { Id = 6, Isbn = "978-0-00-000007-7", CardNumber = 1004, IssuedAt = today.AddDays(-18), DueAt = today.AddDays(-4), ReturnedAt = null }
            ]
        };
    }
}
