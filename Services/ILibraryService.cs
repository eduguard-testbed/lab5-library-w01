using Library.Models;

namespace Library.Services;

// DTO-записи (record) для формування статистики бібліотеки
public record PopularBookStat(string Isbn, string Title, string Author, int LoanCount);

public record OverdueReaderStat(int CardNumber, string FullName, string Phone, int OverdueCount, decimal TotalFine);

public record MonthlyLoanStat(int Month, int LoanCount);

public record LibraryStatistics(
    IReadOnlyList<PopularBookStat> TopBooks,
    IReadOnlyList<OverdueReaderStat> OverdueReaders,
    double AverageLoanDays,
    IReadOnlyList<MonthlyLoanStat> MonthlyLoans);

public interface ILibraryService
{
    void AddBook(Book book);
    void UpdateBook(Book book);
    void RemoveBook(string isbn);

    void AddReader(Reader reader);
    void UpdateReader(Reader reader);
    void RemoveReader(int cardNumber);

    Loan IssueBook(string isbn, int cardNumber, DateTime now);
    decimal ReturnBook(int loanId, DateTime now);

    IReadOnlyList<Book> SearchBooks(string? text, int? year, string? genre, string sortBy);

    // Додаткові методи для перегляду даних і статистики
    IReadOnlyList<Book> GetAllBooks();
    Book? GetBookByIsbn(string isbn);
    int GetAvailableCopies(string isbn);

    IReadOnlyList<Reader> GetAllReaders();
    Reader? GetReaderByCard(int cardNumber);
    int GetActiveLoanCountForReader(int cardNumber);

    IReadOnlyList<Loan> GetActiveLoans();
    IReadOnlyList<Loan> GetAllLoans();
    LibraryStatistics GetStatistics(int year, DateTime now);
}
