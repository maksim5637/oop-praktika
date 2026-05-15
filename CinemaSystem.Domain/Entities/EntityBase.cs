using CinemaSystem.Domain.Enums;
using CinemaSystem.Domain.Interfaces;

namespace CinemaSystem.Domain.Entities
{
    /// <summary>
    /// Базовий абстрактний клас для всіх сутностей системи.
    /// Реалізує IEntity, ISoftDeletable.
    /// Демонструє: абстрактний клас, virtual/override, поліморфізм.
    /// </summary>
    public abstract class EntityBase : IEntity, ISoftDeletable
    {
        // ── IEntity ──────────────────────────────────────────────────────
        public Guid Id { get; protected init; }
        public DateTime CreatedAt { get; protected init; }

        // ── ISoftDeletable ───────────────────────────────────────────────
        public bool IsDeleted { get; protected set; }
        public DateTime? DeletedAt { get; protected set; }

        // ── Захищений конструктор ─────────────────────────────────────────
        protected EntityBase()
        {
            Id        = Guid.NewGuid();
            CreatedAt = DateTime.UtcNow;
        }

        // ── Virtual методи — можна перевизначити у нащадках ───────────────
        /// <summary>М'яке видалення — базова реалізація.</summary>
        public virtual void SoftDelete()
        {
            IsDeleted = true;
            DeletedAt = DateTime.UtcNow;
        }

        /// <summary>
        /// Перевірка активності — за замовчуванням просто !IsDeleted.
        /// Нащадки можуть розширити через override.
        /// </summary>
        public virtual bool IsActive() => !IsDeleted;

        /// <summary>
        /// Форматований рядок для виводу — нащадки зобов'язані перевизначити.
        /// </summary>
        public abstract override string ToString();

        // ── Equals / GetHashCode ───────────────────────────────────────────
        public override bool Equals(object? obj)
        {
            if (obj is not EntityBase other) return false;
            if (ReferenceEquals(this, other)) return true;
            return Id == other.Id;
        }

        public override int GetHashCode() => HashCode.Combine(Id);
    }

    // ════════════════════════════════════════════════════════════════════
    // Розширена ієрархія: спеціалізовані типи сеансів
    // ════════════════════════════════════════════════════════════════════

    /// <summary>
    /// Базовий абстрактний клас для сеансів.
    /// Визначає спільну поведінку: розрахунок ціни та валідація.
    /// </summary>
    public abstract class ScreeningBase : EntityBase
    {
        public Movie Movie { get; protected init; }
        public Hall Hall { get; protected init; }
        public DateTime StartTime { get; protected set; }
        public ScreeningFormat Format { get; protected init; }

        protected readonly HashSet<Guid> ReservedSeatIds = new();
        public int AvailableSeats => Hall.TotalCapacity - ReservedSeatIds.Count;
        public IReadOnlySet<Guid> Reserved => ReservedSeatIds;

        protected ScreeningBase(Movie movie, Hall hall, DateTime startTime, ScreeningFormat format)
        {
            Movie     = movie ?? throw new ArgumentNullException(nameof(movie));
            Hall      = hall  ?? throw new ArgumentNullException(nameof(hall));
            StartTime = startTime > DateTime.UtcNow ? startTime
                : throw new ArgumentException("Час сеансу має бути в майбутньому.");
            Format    = format;
        }

        // ── Virtual: базова надбавка за формат ────────────────────────────
        public virtual decimal GetFormatMultiplier() => Format switch
        {
            ScreeningFormat.Standard2D => 1.0m,
            ScreeningFormat.Format3D   => 1.25m,
            ScreeningFormat.IMAX       => 1.5m,
            ScreeningFormat.DolbyAtmos => 1.4m,
            _                          => 1.0m
        };

        // ── Virtual: розрахунок ціни квитка ───────────────────────────────
        public virtual decimal CalculateTicketPrice(Seat seat) =>
            Movie.BasePrice * seat.GetPriceMultiplier() * GetFormatMultiplier();

        public bool IsSeatAvailable(Guid seatId) => !ReservedSeatIds.Contains(seatId);

        public bool ReserveSeat(Guid seatId)
        {
            if (!IsActive() || ReservedSeatIds.Contains(seatId)) return false;
            ReservedSeatIds.Add(seatId);
            return true;
        }

        public bool ReleaseSeat(Guid seatId) => ReservedSeatIds.Remove(seatId);

        public override string ToString() =>
            $"\"{Movie.Title}\" | {StartTime:dd.MM.yyyy HH:mm} | {Hall.Name} | {Format}";
    }

    /// <summary>
    /// Звичайний кіносеанс — конкретна реалізація ScreeningBase.
    /// </summary>
    public class RegularScreening : ScreeningBase
    {
        public RegularScreening(Movie movie, Hall hall, DateTime startTime,
            ScreeningFormat format = ScreeningFormat.Standard2D)
            : base(movie, hall, startTime, format) { }

        public override string ToString() =>
            $"[Звичайний] {base.ToString()} | Вільно: {AvailableSeats}/{Hall.TotalCapacity}";
    }

    /// <summary>
    /// Прем'єрний сеанс — надбавка +20% до ціни.
    /// Демонструє override GetFormatMultiplier() та CalculateTicketPrice().
    /// </summary>
    public class PremiereScreening : ScreeningBase
    {
        public const decimal PremiereSurcharge = 1.20m;

        public PremiereScreening(Movie movie, Hall hall, DateTime startTime,
            ScreeningFormat format = ScreeningFormat.IMAX)
            : base(movie, hall, startTime, format) { }

        /// <summary>
        /// Override: прем'єрний сеанс має додаткову надбавку 20%.
        /// Викликає base.GetFormatMultiplier() та множить на коефіцієнт.
        /// </summary>
        public override decimal GetFormatMultiplier() =>
            base.GetFormatMultiplier() * PremiereSurcharge;

        public override string ToString() =>
            $"[ПРЕМ'ЄРА] {base.ToString()} | +20% | Вільно: {AvailableSeats}/{Hall.TotalCapacity}";
    }

    /// <summary>
    /// Ранковий сеанс — знижка 10% на всі квитки.
    /// </summary>
    public class MorningScreening : ScreeningBase
    {
        public const decimal MorningDiscount = 0.90m;

        public MorningScreening(Movie movie, Hall hall, DateTime startTime,
            ScreeningFormat format = ScreeningFormat.Standard2D)
            : base(movie, hall, startTime, format)
        {
            if (startTime.Hour >= 12)
                throw new ArgumentException("Ранковий сеанс має починатись до 12:00.");
        }

        /// <summary>Override: ранковий сеанс — знижка 10%.</summary>
        public override decimal CalculateTicketPrice(Seat seat) =>
            base.CalculateTicketPrice(seat) * MorningDiscount;

        public override string ToString() =>
            $"[РАНКОВИЙ −10%] {base.ToString()} | Вільно: {AvailableSeats}/{Hall.TotalCapacity}";
    }
}
