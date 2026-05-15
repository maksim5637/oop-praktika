using CinemaSystem.Domain.Enums;
using CinemaSystem.Domain.Interfaces;

namespace CinemaSystem.Domain.Entities
{
    /// <summary>
    /// Квиток — результат успішного бронювання.
    /// Реалізує IPriceable для патерну Decorator.
    /// Демонструє: інкапсуляцію, конструктори,
    /// ToString / Equals / GetHashCode.
    /// </summary>
    public sealed class Ticket : IEntity, ISoftDeletable, IPriceable, IEquatable<Ticket>
    {
        // ── IEntity ──────────────────────────────────────────────────────
        public Guid Id { get; private init; }
        public DateTime CreatedAt { get; private init; }

        // ── ISoftDeletable ───────────────────────────────────────────────
        public bool IsDeleted { get; private set; }
        public DateTime? DeletedAt { get; private set; }

        // ── Публічні властивості ──────────────────────────────────────────
        public Screening Screening { get; private init; }
        public Seat Seat { get; private init; }
        public Viewer Viewer { get; private init; }
        public TicketStatus Status { get; private set; }
        public decimal OriginalPrice { get; private init; }
        public string BookingCode { get; private init; }
        public DateTime? UsedAt { get; private set; }

        // ── 1. Основний конструктор (private) ────────────────────────────
        private Ticket()
        {
            Id          = Guid.NewGuid();
            CreatedAt   = DateTime.UtcNow;
            Screening   = null!;
            Seat        = null!;
            Viewer      = null!;
            BookingCode = GenerateBookingCode();
            Status      = TicketStatus.Reserved;
        }

        // ── 2. Конструктор з усіма параметрами ───────────────────────────
        public Ticket(Screening screening, Seat seat, Viewer viewer) : this()
        {
            Screening = screening ?? throw new ArgumentNullException(nameof(screening));
            Seat      = seat      ?? throw new ArgumentNullException(nameof(seat));
            Viewer    = viewer    ?? throw new ArgumentNullException(nameof(viewer));

            // Базова ціна = ціна фільму × надбавка місця × надбавка формату
            OriginalPrice = screening.Movie.BasePrice
                          * seat.GetPriceMultiplier()
                          * screening.GetFormatPriceMultiplier();
        }

        // ── 3. Конструктор з явною ціною (перевантаження) ────────────────
        public Ticket(Screening screening, Seat seat, Viewer viewer,
                      decimal overridePrice) : this(screening, seat, viewer)
        {
            OriginalPrice = overridePrice > 0
                ? overridePrice
                : throw new ArgumentOutOfRangeException(nameof(overridePrice));
        }

        // ── 4. Копіювальний конструктор ───────────────────────────────────
        public Ticket(Ticket other) : this()
        {
            ArgumentNullException.ThrowIfNull(other);
            Screening     = other.Screening;
            Seat          = other.Seat;
            Viewer        = other.Viewer;
            OriginalPrice = other.OriginalPrice;
            Status        = other.Status;
        }

        // ── IPriceable ────────────────────────────────────────────────────
        public decimal GetPrice() => OriginalPrice;

        public string GetDescription() =>
            $"Квиток [{BookingCode}]: \"{Screening.Movie.Title}\" | " +
            $"{Seat} | {Screening.StartTime:dd.MM HH:mm} | {OriginalPrice:C}";

        // ── Методи домену ──────────────────────────────────────────────────
        public void Confirm()
        {
            if (Status != TicketStatus.Reserved)
                throw new InvalidOperationException(
                    $"Неможливо підтвердити квиток зі статусом {Status}.");
            Status = TicketStatus.Sold;
        }

        public void Use()
        {
            if (Status != TicketStatus.Sold)
                throw new InvalidOperationException("Можна використати лише оплачений квиток.");
            Status = TicketStatus.Used;
            UsedAt = DateTime.UtcNow;
        }

        public void Cancel()
        {
            if (Status is TicketStatus.Used or TicketStatus.Cancelled)
                throw new InvalidOperationException($"Квиток вже {Status}.");
            Status = TicketStatus.Cancelled;
            Screening.ReleaseSeat(Seat.Id);
        }

        public void SoftDelete()
        {
            IsDeleted = true;
            DeletedAt = DateTime.UtcNow;
        }

        // ── ToString ───────────────────────────────────────────────────────
        public override string ToString() =>
            $"[{BookingCode}] {Seat} | \"{Screening.Movie.Title}\" | " +
            $"Ціна: {OriginalPrice:C} | Статус: {Status}";

        // ── Equals ─────────────────────────────────────────────────────────
        /// <summary>Рівність за унікальним кодом бронювання.</summary>
        public bool Equals(Ticket? other)
        {
            if (other is null) return false;
            if (ReferenceEquals(this, other)) return true;
            return Id == other.Id && BookingCode == other.BookingCode;
        }

        public override bool Equals(object? obj) => Equals(obj as Ticket);

        // ── GetHashCode ────────────────────────────────────────────────────
        public override int GetHashCode() => HashCode.Combine(Id, BookingCode);

        public static bool operator ==(Ticket? left, Ticket? right) =>
            left is null ? right is null : left.Equals(right);

        public static bool operator !=(Ticket? left, Ticket? right) => !(left == right);

        // ── Приватні допоміжні методи ──────────────────────────────────────
        private static string GenerateBookingCode() =>
            $"CIN-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpper()}";
    }
}
