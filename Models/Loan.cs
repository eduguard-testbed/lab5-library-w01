namespace Library.Models;

// Модель запису про видачу книги читачу
public class Loan
{
    public const int LoanPeriodDays = 14;
    public const decimal DailyFineUah = 5m;

    public int Id { get; set; }
    public string Isbn { get; set; } = "";
    public int CardNumber { get; set; }
    public DateTime IssuedAt { get; set; }
    public DateTime DueAt { get; set; }
    public DateTime? ReturnedAt { get; set; }

    public bool IsReturned => ReturnedAt.HasValue;

    // Кількість днів прострочення на вказану дату
    public int GetOverdueDays(DateTime asOf)
    {
        var referenceDate = (ReturnedAt ?? asOf).Date;
        var days = (referenceDate - DueAt.Date).Days;
        return days > 0 ? days : 0;
    }

    // Розрахунок штрафу (5 грн за кожен день прострочення)
    public decimal CalculateFine(DateTime asOf) => GetOverdueDays(asOf) * DailyFineUah;
}
