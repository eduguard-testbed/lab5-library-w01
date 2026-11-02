namespace Library.Models;

// Модель читача бібліотеки
public class Reader
{
    public int CardNumber { get; set; }
    public string FullName { get; set; } = "";
    public string Phone { get; set; } = "";
    public DateTime RegisteredAt { get; set; }

    public override string ToString() =>
        $"№{CardNumber} | {FullName} | Тел.: {Phone} | Реєстрація: {RegisteredAt:dd.MM.yyyy}";
}
