using CinemaSystem.Domain.Entities;
using CinemaSystem.Domain.Enums;

namespace CinemaSystem.Application.Exceptions
{
    // ════════════════════════════════════════════════════════════════════
    // ЗАВДАННЯ 6 — Custom Exceptions
    // ════════════════════════════════════════════════════════════════════

    /// <summary>Базовий виняток для всієї доменної логіки.</summary>
    public class CinemaException : Exception
    {
        public string Code { get; }
        public CinemaException(string code, string message) : base(message) => Code = code;
        public CinemaException(string code, string message, Exception inner)
            : base(message, inner) => Code = code;
    }

    public class BookingException : CinemaException
    {
        public Guid ScreeningId { get; }
        public Guid SeatId { get; }
        public BookingException(Guid screeningId, Guid seatId, string message)
            : base("BOOKING_ERROR", message)
        { ScreeningId = screeningId; SeatId = seatId; }
    }

    public class SeatAlreadyReservedException : BookingException
    {
        public SeatAlreadyReservedException(Guid screeningId, Guid seatId)
            : base(screeningId, seatId,
                  $"Місце {seatId} на сеанс {screeningId} вже заброньоване.") { }
    }

    public class ScreeningNotFoundException : CinemaException
    {
        public Guid ScreeningId { get; }
        public ScreeningNotFoundException(Guid id)
            : base("SCREENING_NOT_FOUND", $"Сеанс {id} не знайдено.")
        { ScreeningId = id; }
    }

    public class InvalidPriceException : CinemaException
    {
        public decimal AttemptedPrice { get; }
        public InvalidPriceException(decimal price)
            : base("INVALID_PRICE", $"Ціна {price:C} є некоректною. Має бути > 0.")
        { AttemptedPrice = price; }
    }

    public class ViewerBannedException : CinemaException
    {
        public Guid ViewerId { get; }
        public ViewerBannedException(Guid viewerId)
            : base("VIEWER_BANNED", $"Акаунт глядача {viewerId} заблоковано.")
        { ViewerId = viewerId; }
    }
}

namespace CinemaSystem.Application.Factories
{
    // ════════════════════════════════════════════════════════════════════
    // ЗАВДАННЯ 6 — Factory Method pattern
    // ════════════════════════════════════════════════════════════════════

    /// <summary>
    /// Фабрика сеансів — ізолює логіку створення різних типів Screening.
    /// Factory Method: визначає інтерфейс створення, нащадки змінюють тип.
    /// </summary>
    public static class ScreeningFactory
    {
        public static ScreeningBase Create(
            string type, Movie movie, Hall hall, DateTime startTime,
            ScreeningFormat format = ScreeningFormat.Standard2D) =>
            type.ToUpperInvariant() switch
            {
                "REGULAR"   => new RegularScreening(movie, hall, startTime, format),
                "PREMIERE"  => new PremiereScreening(movie, hall, startTime, format),
                "MORNING"   => new MorningScreening(movie, hall, startTime, format),
                _ => throw new ArgumentException($"Невідомий тип сеансу: {type}")
            };
    }

    /// <summary>Фабрика глядачів з різними типами знижок.</summary>
    public static class ViewerFactory
    {
        public static Viewer CreateStudent(string firstName, string lastName, string email) =>
            new(firstName, lastName, email,
                DateTime.Today.AddYears(-20), isStudent: true);

        public static Viewer CreateSenior(string firstName, string lastName, string email) =>
            new(firstName, lastName, email,
                DateTime.Today.AddYears(-65));

        public static Viewer CreateMilitary(string firstName, string lastName, string email) =>
            new(firstName, lastName, email,
                DateTime.Today.AddYears(-30), isMilitary: true);
    }
}

namespace CinemaSystem.Application.Events
{
    // ════════════════════════════════════════════════════════════════════
    // ЗАВДАННЯ 6 — Observer pattern через події C#
    // ════════════════════════════════════════════════════════════════════

    /// <summary>EventArgs для події бронювання.</summary>
    public class BookingEventArgs : EventArgs
    {
        public Guid OrderId { get; init; }
        public string ViewerName { get; init; } = string.Empty;
        public decimal TotalAmount { get; init; }
        public DateTime OccurredAt { get; init; } = DateTime.UtcNow;
    }

    /// <summary>EventArgs для події скасування.</summary>
    public class CancellationEventArgs : EventArgs
    {
        public Guid OrderId { get; init; }
        public string Reason { get; init; } = string.Empty;
        public DateTime OccurredAt { get; init; } = DateTime.UtcNow;
    }

    /// <summary>
    /// Видавець подій (Publisher) — сервіс бронювання з подіями.
    /// Observer через стандартний механізм event / EventHandler&lt;T&gt;.
    /// </summary>
    public class ObservableBookingService
    {
        // ── Події (Observer point) ─────────────────────────────────────
        public event EventHandler<BookingEventArgs>?     BookingConfirmed;
        public event EventHandler<CancellationEventArgs>? BookingCancelled;
        public event EventHandler<BookingEventArgs>?     LowSeatsWarning;

        private readonly Dictionary<Guid, ScreeningBase> _screenings = new();
        private readonly Dictionary<Guid, Domain.Entities.Viewer> _viewers = new();
        private readonly List<Domain.Entities.Order> _orders = new();
        private const int LowSeatsThreshold = 3;

        public void RegisterScreening(ScreeningBase s) => _screenings[s.Id] = s;
        public void RegisterViewer(Domain.Entities.Viewer v) => _viewers[v.Id] = v;

        /// <summary>Підтвердити замовлення і сповістити підписників.</summary>
        public void ConfirmOrder(Domain.Entities.Order order)
        {
            order.Confirm();
            _orders.Add(order);

            // Сповіщення: замовлення підтверджено
            BookingConfirmed?.Invoke(this, new BookingEventArgs
            {
                OrderId     = order.Id,
                ViewerName  = order.Viewer.FullName,
                TotalAmount = order.TotalAmount
            });

            // Перевірка: мало місць залишилось
            foreach (var ticket in order.Tickets)
            {
                if (_screenings.TryGetValue(ticket.Screening.Id, out var sc)
                    && sc.AvailableSeats <= LowSeatsThreshold)
                {
                    LowSeatsWarning?.Invoke(this, new BookingEventArgs
                    {
                        OrderId    = order.Id,
                        ViewerName = $"Залишилось {sc.AvailableSeats} місць на \"{sc.Movie.Title}\""
                    });
                }
            }
        }

        /// <summary>Скасувати замовлення і сповістити підписників.</summary>
        public void CancelOrder(Domain.Entities.Order order, string reason = "")
        {
            order.Cancel();
            BookingCancelled?.Invoke(this, new CancellationEventArgs
            {
                OrderId = order.Id,
                Reason  = reason
            });
        }
    }

    // ── Конкретні підписники (Observers) ──────────────────────────────

    /// <summary>Логер — підписник на всі події системи.</summary>
    public class BookingLogger
    {
        private readonly List<string> _log = new();
        public IReadOnlyList<string> Log => _log.AsReadOnly();

        public void OnBookingConfirmed(object? sender, BookingEventArgs e)
        {
            var msg = $"[{e.OccurredAt:HH:mm:ss}] ПІДТВЕРДЖЕНО: {e.ViewerName} | Сума: {e.TotalAmount:C}";
            _log.Add(msg);
            Console.WriteLine(msg);
        }

        public void OnBookingCancelled(object? sender, CancellationEventArgs e)
        {
            var msg = $"[{e.OccurredAt:HH:mm:ss}] СКАСОВАНО: #{e.OrderId.ToString()[..8]} | {e.Reason}";
            _log.Add(msg);
            Console.WriteLine(msg);
        }

        public void OnLowSeats(object? sender, BookingEventArgs e)
        {
            var msg = $"[{e.OccurredAt:HH:mm:ss}] ⚠ ПОПЕРЕДЖЕННЯ: {e.ViewerName}";
            _log.Add(msg);
            Console.WriteLine(msg);
        }
    }
}
