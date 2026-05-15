// ============================================================
//  CinemaSystem — Demo (Program.cs)
//  Демонстрація Builder + Decorator + Chain of Responsibility
// ============================================================

using CinemaSystem.Application.Builders;
using CinemaSystem.Application.Decorators;
using CinemaSystem.Application.Services;
using CinemaSystem.Domain.Entities;
using CinemaSystem.Domain.Enums;
using CinemaSystem.Domain.Interfaces;

Console.OutputEncoding = System.Text.Encoding.UTF8;

PrintHeader("🎬 СИСТЕМА КІНОПРОКАТУ — ДЕМОНСТРАЦІЯ ПАТЕРНІВ");

// ── 1. Створення тестових даних ──────────────────────────────────────
PrintSection("1. Ініціалізація даних");

var movie1 = new Movie("Дюна: Частина Друга", "Продовження епічної саги",
    2024, 165, Genre.SciFi, "Дені Вілнев", 150m, 8.5);
var movie2 = new Movie("Фуріоса", "Приквел Шаленого Макса",
    2024, 148, Genre.Action, "Джордж Міллер", 120m, 7.8);

Console.WriteLine($"  Фільм 1: {movie1}");
Console.WriteLine($"  Фільм 2: {movie2}");

// Зал з місцями різних типів
var hall = new Hall("Зал IMAX №1");
for (int row = 1; row <= 3; row++)
    for (int num = 1; num <= 5; num++)
    {
        var type = (row == 3 && num >= 3) ? SeatType.VIP : 
                   (row == 2) ? SeatType.Premium : SeatType.Standard;
        hall.AddSeat(new Seat(row, num, type));
    }
Console.WriteLine($"\n  {hall}");

var screening1 = new Screening(movie1, hall, DateTime.UtcNow.AddHours(4), ScreeningFormat.IMAX);
var screening2 = new Screening(movie2, hall, DateTime.UtcNow.AddHours(7));
Console.WriteLine($"  Сеанс 1: {screening1}");
Console.WriteLine($"  Сеанс 2: {screening2}");

// Глядачі
var student = new Viewer("Іванна", "Петренко", "ivanna@uni.ua",
    new DateTime(2002, 3, 20), isStudent: true);
var senior = new Viewer("Михайло", "Гриценко", "mykhailo@mail.ua",
    new DateTime(1958, 7, 10));
var regular = new Viewer("Олег", "Бондаренко", "oleg@mail.ua",
    new DateTime(1990, 11, 5));
regular.AddBonusPoints(200);

Console.WriteLine($"\n  {student}");
Console.WriteLine($"  {senior}");
Console.WriteLine($"  {regular}");

// ── 2. Chain of Responsibility ────────────────────────────────────────
PrintSection("2. Chain of Responsibility — Валідація бронювання");

var service = new BookingService();
service.RegisterScreening(screening1);
service.RegisterScreening(screening2);
service.RegisterViewer(student);
service.RegisterViewer(senior);
service.RegisterViewer(regular);

// Тест ланцюга: невалідне місце
Console.WriteLine("\n  > Спроба бронювання неіснуючого сеансу:");
var failResult = service.Book(student.Id, [(Guid.NewGuid(), Guid.NewGuid())]);
Console.WriteLine($"    {failResult}");

// ── 3. Builder pattern ────────────────────────────────────────────────
PrintSection("3. Builder — Формування замовлення");

var seat1 = hall.Seats.First(s => s.Row == 1 && s.Number == 1);
var seat2 = hall.Seats.First(s => s.Row == 1 && s.Number == 2);

Console.WriteLine($"\n  Студентка {student.FirstName} бронює 2 місця + промокод STUDENT15:");
var studentResult = service.Book(
    student.Id,
    [(screening1.Id, seat1.Id), (screening1.Id, seat2.Id)],
    promoCode: "STUDENT15"
);
Console.WriteLine($"  {studentResult}");

// ── 4. Decorator pattern ──────────────────────────────────────────────
PrintSection("4. Decorator — Розрахунок знижок");

// Пенсіонер
var seatForSenior = hall.Seats.First(s => s.Row == 2 && s.Number == 1);
var seniorTicket = new Ticket(screening1, seatForSenior, senior);

Console.WriteLine("\n  Базовий квиток:");
Console.WriteLine($"    {seniorTicket.GetDescription()}");

IPriceable decorated = new SeniorDiscountDecorator(seniorTicket);
Console.WriteLine("\n  Після знижки пенсіонера:");
Console.WriteLine($"    {decorated.GetDescription()}");
Console.WriteLine($"    Ціна: {decorated.GetPrice():C}");

// Ранній сеанс
var earningMorning = new Screening(movie2, hall, DateTime.Today.AddDays(1).AddHours(10).ToUniversalTime());
var seatMorning = hall.Seats.First(s => s.Row == 1 && s.Number == 3);
var morningTicket = new Ticket(earningMorning, seatMorning, regular);

decorated = new EarlyBirdDiscountDecorator(morningTicket, earningMorning.StartTime);
decorated = new LoyaltyDiscountDecorator(decorated, 50);

Console.WriteLine("\n  Ранній сеанс + бонусні бали (50):");
Console.WriteLine($"    {decorated.GetDescription()}");
Console.WriteLine($"    Ціна: {decorated.GetPrice():C}");

// ── 5. Копіювальні конструктори ───────────────────────────────────────
PrintSection("5. Копіювальні конструктори");

var movieCopy = new Movie(movie1);
Console.WriteLine($"\n  Оригінал: ID={movie1.Id.ToString()[..8]}  Назва={movie1.Title}");
Console.WriteLine($"  Копія:    ID={movieCopy.Id.ToString()[..8]}  Назва={movieCopy.Title}");
Console.WriteLine($"  Незалежність: {(movie1.Id != movieCopy.Id ? "✅ різні ID" : "❌ той самий ID")}");

// ── 6. IDisposable ────────────────────────────────────────────────────
PrintSection("6. IDisposable та lifecyle");

using var disposableMovie = new Movie("Тест IDisposable", "...", 2024, 90, Genre.Drama, "Режисер", 50m);
Console.WriteLine($"\n  Об'єкт створено: {disposableMovie.Title}");
Console.WriteLine("  Об'єкт вийшов з блоку using → Dispose() викликано автоматично");

// ── 7. Успішне замовлення з бонусами ─────────────────────────────────
PrintSection("7. Повне замовлення — Regular viewer з бонусними балами");

var seatReg1 = hall.Seats.First(s => s.Row == 3 && s.Number == 3); // VIP
var regResult = service.Book(
    regular.Id,
    [(screening2.Id, seatReg1.Id)],
    bonusPointsToUse: 100
);
Console.WriteLine($"\n  {regResult}");
if (regResult.IsSuccess)
{
    Console.WriteLine("\n  Розбивка цін:");
    foreach (var line in regResult.PriceBreakdown)
        Console.WriteLine($"    • {line}");
}

Console.WriteLine("\n" + new string('═', 60));
Console.WriteLine("  Демонстрацію завершено. Усі патерни проілюстровано.");
Console.WriteLine(new string('═', 60));

// ── Helpers ────────────────────────────────────────────────────────────
static void PrintHeader(string text)
{
    Console.WriteLine(new string('═', 60));
    Console.WriteLine($"  {text}");
    Console.WriteLine(new string('═', 60));
}

static void PrintSection(string text)
{
    Console.WriteLine($"\n{'─',1} {text} ".PadRight(59, '─'));
}
