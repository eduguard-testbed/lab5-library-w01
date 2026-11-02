using Library.Models;
using Library.Storage;

namespace Library.Services;

// Основний сервіс для керування бібліотекою та бізнес-правилами
public class LibraryService : ILibraryService
{
    public const int MaxActiveLoansPerReader = 3;

    private readonly IRepository _repository;
    private readonly LibraryData _data;

    public LibraryService(IRepository repository)
    {
        _repository = repository;
        _data = _repository.Load();
    }

    public void AddBook(Book book)
    {
        ValidateBook(book);

        if (GetBookByIsbn(book.Isbn) is not null)
        {
            throw new InvalidOperationException($"Книга з ISBN {book.Isbn} уже існує в каталозі.");
        }

        _data.Books.Add(book);
        _repository.Save(_data);
    }

    public void UpdateBook(Book book)
    {
        ValidateBook(book);

        var existing = GetBookByIsbn(book.Isbn)
            ?? throw new KeyNotFoundException($"Книгу з ISBN {book.Isbn} не знайдено.");

        var activeLoans = GetActiveLoanCountForBook(book.Isbn);
        if (book.Copies < activeLoans)
        {
            throw new InvalidOperationException(
                $"Не можна встановити кількість примірників ({book.Copies}) меншою за кількість виданих ({activeLoans}).");
        }

        existing.Title = book.Title.Trim();
        existing.Author = book.Author.Trim();
        existing.Year = book.Year;
        existing.Genre = book.Genre.Trim();
        existing.Copies = book.Copies;

        _repository.Save(_data);
    }

    public void RemoveBook(string isbn)
    {
        var existing = GetBookByIsbn(isbn)
            ?? throw new KeyNotFoundException($"Книгу з ISBN {isbn} не знайдено.");

        if (GetActiveLoanCountForBook(isbn) > 0)
        {
            throw new InvalidOperationException("Не можна видалити книгу, яка зараз видана читачам.");
        }

        _data.Books.Remove(existing);
        _repository.Save(_data);
    }

    public void AddReader(Reader reader)
    {
        ValidateReader(reader);

        if (GetReaderByCard(reader.CardNumber) is not null)
        {
            throw new InvalidOperationException($"Читач із номером квитка {reader.CardNumber} уже зареєстрований.");
        }

        _data.Readers.Add(reader);
        _repository.Save(_data);
    }

    public void UpdateReader(Reader reader)
    {
        ValidateReader(reader);

        var existing = GetReaderByCard(reader.CardNumber)
            ?? throw new KeyNotFoundException($"Читача з квитком №{reader.CardNumber} не знайдено.");

        existing.FullName = reader.FullName.Trim();
        existing.Phone = reader.Phone.Trim();
        existing.RegisteredAt = reader.RegisteredAt;

        _repository.Save(_data);
    }

    public void RemoveReader(int cardNumber)
    {
        var existing = GetReaderByCard(cardNumber)
            ?? throw new KeyNotFoundException($"Читача з квитком №{cardNumber} не знайдено.");

        if (GetActiveLoanCountForReader(cardNumber) > 0)
        {
            throw new InvalidOperationException("Не можна видалити читача, який має неповернуті книги.");
        }

        _data.Readers.Remove(existing);
        _repository.Save(_data);
    }

    public Loan IssueBook(string isbn, int cardNumber, DateTime now)
    {
        var book = GetBookByIsbn(isbn)
            ?? throw new KeyNotFoundException($"Книгу з ISBN {isbn} не знайдено.");

        var reader = GetReaderByCard(cardNumber)
            ?? throw new KeyNotFoundException($"Читача з квитком №{cardNumber} не знайдено.");

        if (GetAvailableCopies(book.Isbn) <= 0)
        {
            throw new InvalidOperationException($"Усі примірники книги \"{book.Title}\" зараз видані.");
        }

        var readerLoans = GetActiveLoanCountForReader(reader.CardNumber);
        if (readerLoans >= MaxActiveLoansPerReader)
        {
            throw new InvalidOperationException(
                $"Читач {reader.FullName} вже має максимальну кількість книг ({MaxActiveLoansPerReader}).");
        }

        var nextId = _data.Loans.Count == 0 ? 1 : _data.Loans.Max(l => l.Id) + 1;
        var loan = new Loan
        {
            Id = nextId,
            Isbn = book.Isbn,
            CardNumber = reader.CardNumber,
            IssuedAt = now,
            DueAt = now.AddDays(Loan.LoanPeriodDays),
            ReturnedAt = null
        };

        _data.Loans.Add(loan);
        _repository.Save(_data);
        return loan;
    }

    public decimal ReturnBook(int loanId, DateTime now)
    {
        var loan = _data.Loans.FirstOrDefault(l => l.Id == loanId)
            ?? throw new KeyNotFoundException($"Видачу №{loanId} не знайдено.");

        if (loan.IsReturned)
        {
            throw new InvalidOperationException($"Книга за видачею №{loanId} уже була повернута {loan.ReturnedAt:dd.MM.yyyy}.");
        }

        loan.ReturnedAt = now;
        var fine = loan.CalculateFine(now);
        _repository.Save(_data);
        return fine;
    }

    public IReadOnlyList<Book> SearchBooks(string? text, int? year, string? genre, string sortBy)
    {
        IEnumerable<Book> query = _data.Books;

        if (!string.IsNullOrWhiteSpace(text))
        {
            var term = text.Trim();
            query = query.Where(b =>
                b.Title.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                b.Author.Contains(term, StringComparison.OrdinalIgnoreCase));
        }

        if (year.HasValue)
        {
            query = query.Where(b => b.Year == year.Value);
        }

        if (!string.IsNullOrWhiteSpace(genre))
        {
            var genreFilter = genre.Trim();
            query = query.Where(b => b.Genre.Contains(genreFilter, StringComparison.OrdinalIgnoreCase));
        }

        var sorted = (sortBy ?? "").Trim().ToLowerInvariant() switch
        {
            "author" or "автор" => query.OrderBy(b => b.Author).ThenBy(b => b.Title),
            "year" or "рік" => query.OrderBy(b => b.Year).ThenBy(b => b.Title),
            _ => query.OrderBy(b => b.Title).ThenBy(b => b.Author)
        };

        return sorted.ToList();
    }

    public IReadOnlyList<Book> GetAllBooks() =>
        _data.Books.OrderBy(b => b.Title).ToList();

    public Book? GetBookByIsbn(string isbn) =>
        _data.Books.FirstOrDefault(b => b.Isbn.Equals(isbn.Trim(), StringComparison.OrdinalIgnoreCase));

    public int GetAvailableCopies(string isbn)
    {
        var book = GetBookByIsbn(isbn);
        if (book is null)
        {
            return 0;
        }

        return Math.Max(0, book.Copies - GetActiveLoanCountForBook(book.Isbn));
    }

    public IReadOnlyList<Reader> GetAllReaders() =>
        _data.Readers.OrderBy(r => r.CardNumber).ToList();

    public Reader? GetReaderByCard(int cardNumber) =>
        _data.Readers.FirstOrDefault(r => r.CardNumber == cardNumber);

    public int GetActiveLoanCountForReader(int cardNumber) =>
        _data.Loans.Count(l => l.CardNumber == cardNumber && !l.IsReturned);

    public IReadOnlyList<Loan> GetActiveLoans() =>
        _data.Loans.Where(l => !l.IsReturned).OrderBy(l => l.DueAt).ToList();

    public IReadOnlyList<Loan> GetAllLoans() =>
        _data.Loans.OrderByDescending(l => l.IssuedAt).ToList();

    public LibraryStatistics GetStatistics(int year, DateTime now)
    {
        var topBooks = _data.Loans
            .GroupBy(l => l.Isbn, StringComparer.OrdinalIgnoreCase)
            .Select(g =>
            {
                var book = GetBookByIsbn(g.Key);
                return new PopularBookStat(
                    g.Key,
                    book?.Title ?? "Невідома книга",
                    book?.Author ?? "—",
                    g.Count());
            })
            .OrderByDescending(s => s.LoanCount)
            .ThenBy(s => s.Title)
            .Take(5)
            .ToList();

        var overdueReaders = _data.Loans
            .Where(l => !l.IsReturned && l.GetOverdueDays(now) > 0)
            .GroupBy(l => l.CardNumber)
            .Select(g =>
            {
                var reader = GetReaderByCard(g.Key);
                return new OverdueReaderStat(
                    g.Key,
                    reader?.FullName ?? "Невідомий читач",
                    reader?.Phone ?? "—",
                    g.Count(),
                    g.Sum(l => l.CalculateFine(now)));
            })
            .OrderByDescending(r => r.TotalFine)
            .ThenBy(r => r.FullName)
            .ToList();

        var returnedLoans = _data.Loans.Where(l => l.IsReturned).ToList();
        var averageDays = returnedLoans.Count > 0
            ? returnedLoans.Average(l => Math.Max(0, (l.ReturnedAt!.Value - l.IssuedAt).TotalDays))
            : 0.0;

        var monthlyLoans = Enumerable.Range(1, 12)
            .Select(month => new MonthlyLoanStat(
                month,
                _data.Loans.Count(l => l.IssuedAt.Year == year && l.IssuedAt.Month == month)))
            .ToList();

        return new LibraryStatistics(topBooks, overdueReaders, averageDays, monthlyLoans);
    }

    private int GetActiveLoanCountForBook(string isbn) =>
        _data.Loans.Count(l => l.Isbn.Equals(isbn.Trim(), StringComparison.OrdinalIgnoreCase) && !l.IsReturned);

    private static void ValidateBook(Book book)
    {
        if (string.IsNullOrWhiteSpace(book.Isbn))
            throw new ArgumentException("ISBN не може бути порожнім.");
        if (string.IsNullOrWhiteSpace(book.Title))
            throw new ArgumentException("Назва книги не може бути порожньою.");
        if (string.IsNullOrWhiteSpace(book.Author))
            throw new ArgumentException("Автор не може бути порожнім.");
        if (string.IsNullOrWhiteSpace(book.Genre))
            throw new ArgumentException("Жанр не може бути порожнім.");
        if (book.Year < 1450 || book.Year > DateTime.Now.Year + 1)
            throw new ArgumentException($"Рік видання має бути в межах 1450–{DateTime.Now.Year + 1}.");
        if (book.Copies < 0)
            throw new ArgumentException("Кількість примірників не може бути від'ємною.");
    }

    private static void ValidateReader(Reader reader)
    {
        if (reader.CardNumber <= 0)
            throw new ArgumentException("Номер квитка має бути додатним числом.");
        if (string.IsNullOrWhiteSpace(reader.FullName))
            throw new ArgumentException("ПІБ читача не може бути порожнім.");
        if (string.IsNullOrWhiteSpace(reader.Phone))
            throw new ArgumentException("Номер телефону не може бути порожнім.");
    }
}
