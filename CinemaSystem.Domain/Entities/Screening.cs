using CinemaSystem.Domain.Enums;
using CinemaSystem.Domain.Interfaces;

namespace CinemaSystem.Domain.Entities
{
    /// <summary>
    /// Сеанс — прив'язка фільму до залу, часу та формату.
    /// Демонструє: інкапсуляцію, три конструктори,
    /// ToString / Equals / GetHashCode.
    /// </summary>
    public sealed class Screening : IEntity, ISoftDeletable, IEquatable<Screening>
    {
        // ── Приватні поля ────────────────────────────────────────────────
        private readonly HashSet<Guid> _reservedSeatIds = new();

        // ── IEntity ──────────────────────────────────────────────────────
        public Guid Id { get; private init; }
        public DateTime CreatedAt { get; private init; }

        // ── ISoftDeletable ───────────────────────────────────────────────
        public bool IsDeleted { get; private set; }
        public DateTime? DeletedAt { get; private set; }

        // ── Публічні властивості ──────────────────────────────────────────
        public Movie Movie { get; private init; }
        public Hall Hall { get; private init; }
        public DateTime StartTime { get; private set; }

        /// <summary>Час кінця сеансу = початок + тривалість + 15 хв прибирання.</summary>
        public DateTime EndTime => StartTime.AddMinutes(Movie.DurationMinutes + 15);

        public ScreeningFormat Format { get; private init; }
        public bool IsActive { get; private set; } = true;

        public IReadOnlySet<Guid> ReservedSeatIds => _reservedSeatIds;
        public int AvailableSeats => Hall.TotalCapacity - _reservedSeatIds.Count;

        // ── 1. Основний конструктор (private) ────────────────────────────
        private Screening()
        {
            Id        = Guid.NewGuid();
            CreatedAt = DateTime.UtcNow;
            Movie = null!;
            Hall  = null!;
        }

        // ── 2. Конструктор з повними параметрами ─────────────────────────
        public Screening(Movie movie, Hall hall, DateTime startTime,
                         ScreeningFormat format = ScreeningFormat.Standard2D) : this()
        {
            Movie  = movie ?? throw new ArgumentNullException(nameof(movie));
            Hall   = hall  ?? throw new ArgumentNullException(nameof(hall));
            StartTime = startTime > DateTime.UtcNow
                ? startTime
                : throw new ArgumentException("Час початку сеансу має бути в майбутньому.", nameof(startTime));
            Format = format;
        }

        // ── 3. Конструктор зі стандартним форматом ────────────────────────
        public Screening(Movie movie, Hall hall, DateTime startTime)
            : this(movie, hall, startTime, ScreeningFormat.Standard2D) { }

        // ── 4. Копіювальний конструктор ───────────────────────────────────
        public Screening(Screening other) : this()
        {
            ArgumentNullException.ThrowIfNull(other);
            Movie     = new Movie(other.Movie);
            Hall      = new Hall(other.Hall);
            StartTime = other.StartTime;
            Format    = other.Format;
            IsActive  = other.IsActive;
            _reservedSeatIds = new HashSet<Guid>(other._reservedSeatIds);
        }

        // ── Методи домену ──────────────────────────────────────────────────
        public bool IsSeatAvailable(Guid seatId) => !_reservedSeatIds.Contains(seatId);

        public bool ReserveSeat(Guid seatId)
        {
            if (!IsActive || _reservedSeatIds.Contains(seatId)) return false;
            _reservedSeatIds.Add(seatId);
            return true;
        }

        public bool ReleaseSeat(Guid seatId) => _reservedSeatIds.Remove(seatId);

        public void Cancel() => IsActive = false;

        public void SoftDelete()
        {
            IsDeleted = true;
            DeletedAt = DateTime.UtcNow;
            IsActive  = false;
        }

        /// <summary>Цінова надбавка за формат показу.</summary>
        public decimal GetFormatPriceMultiplier() => Format switch
        {
            ScreeningFormat.Standard2D => 1.0m,
            ScreeningFormat.Format3D   => 1.25m,
            ScreeningFormat.IMAX       => 1.5m,
            ScreeningFormat.DolbyAtmos => 1.4m,
            _                          => 1.0m
        };

        // ── ToString ───────────────────────────────────────────────────────
        public override string ToString() =>
            $"\"{Movie.Title}\" | {StartTime:dd.MM.yyyy HH:mm} | " +
            $"Зал: {Hall.Name} | {Format} | " +
            $"Вільно: {AvailableSeats}/{Hall.TotalCapacity}";

        // ── Equals ─────────────────────────────────────────────────────────
        public bool Equals(Screening? other)
        {
            if (other is null) return false;
            if (ReferenceEquals(this, other)) return true;
            return Id == other.Id;
        }

        public override bool Equals(object? obj) => Equals(obj as Screening);

        // ── GetHashCode ────────────────────────────────────────────────────
        public override int GetHashCode() => HashCode.Combine(Id);

        public static bool operator ==(Screening? left, Screening? right) =>
            left is null ? right is null : left.Equals(right);

        public static bool operator !=(Screening? left, Screening? right) => !(left == right);
    }
}
