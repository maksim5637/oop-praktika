using CinemaSystem.Domain.Enums;
using CinemaSystem.Domain.Interfaces;

namespace CinemaSystem.Domain.Entities
{
    /// <summary>
    /// Фільм — центральна сутність доменної моделі.
    /// Демонструє: інкапсуляцію (private поля + публічні властивості з валідацією),
    /// три перевантажені конструктори, ToString / Equals / GetHashCode, IDisposable.
    /// </summary>
    public sealed class Movie : IEntity, ISoftDeletable, IDisposable, IEquatable<Movie>
    {
        // ── Приватні поля (інкапсуляція) ────────────────────────────────
        private bool _disposed;
        private string _title = string.Empty;
        private int _durationMinutes;
        private decimal _basePrice;
        private double _rating;

        // ── IEntity ──────────────────────────────────────────────────────
        public Guid Id { get; private init; }
        public DateTime CreatedAt { get; private init; }

        // ── ISoftDeletable ───────────────────────────────────────────────
        public bool IsDeleted { get; private set; }
        public DateTime? DeletedAt { get; private set; }

        // ── Публічні властивості з валідацією ────────────────────────────
        public string Title
        {
            get => _title;
            private set => _title = !string.IsNullOrWhiteSpace(value)
                ? value.Trim()
                : throw new ArgumentException("Назва фільму не може бути порожньою.", nameof(value));
        }

        public string Description { get; private set; } = string.Empty;
        public int ReleaseYear { get; private set; }

        public int DurationMinutes
        {
            get => _durationMinutes;
            private set => _durationMinutes = value > 0
                ? value
                : throw new ArgumentOutOfRangeException(nameof(value), "Тривалість має бути > 0.");
        }

        public Genre Genre { get; private set; }
        public string Director { get; private set; } = string.Empty;

        public decimal BasePrice
        {
            get => _basePrice;
            private set => _basePrice = value > 0
                ? value
                : throw new ArgumentOutOfRangeException(nameof(value), "Ціна має бути > 0.");
        }

        public double Rating
        {
            get => _rating;
            private set => _rating = Math.Clamp(value, 0.0, 10.0);
        }

        // ── 1. Основний конструктор (private) ────────────────────────────
        private Movie()
        {
            Id = Guid.NewGuid();
            CreatedAt = DateTime.UtcNow;
        }

        // ── 2. Конструктор з повними параметрами ─────────────────────────
        public Movie(string title, string description, int releaseYear,
                     int durationMinutes, Genre genre, string director,
                     decimal basePrice, double rating = 0.0) : this()
        {
            Title       = title;
            Description = description;
            ReleaseYear = releaseYear;
            DurationMinutes = durationMinutes;
            Genre    = genre;
            Director = director;
            BasePrice = basePrice;
            Rating    = rating;
        }

        // ── 3. Конструктор з мінімальними параметрами (перевантаження) ───
        public Movie(string title, Genre genre, decimal basePrice) : this()
        {
            Title     = title;
            Genre     = genre;
            BasePrice = basePrice;
            Director  = "Невідомо";
        }

        // ── 4. Копіювальний конструктор ───────────────────────────────────
        public Movie(Movie other) : this()
        {
            ArgumentNullException.ThrowIfNull(other);
            Title           = other.Title;
            Description     = other.Description;
            ReleaseYear     = other.ReleaseYear;
            DurationMinutes = other.DurationMinutes;
            Genre           = other.Genre;
            Director        = other.Director;
            BasePrice       = other.BasePrice;
            Rating          = other.Rating;
        }

        // ── Методи домену ──────────────────────────────────────────────────
        public void UpdateRating(double newRating)  { EnsureNotDisposed(); Rating    = newRating; }
        public void UpdatePrice(decimal newPrice)   { EnsureNotDisposed(); BasePrice = newPrice;  }

        public void SoftDelete()
        {
            EnsureNotDisposed();
            IsDeleted  = true;
            DeletedAt  = DateTime.UtcNow;
        }

        // ── ToString ───────────────────────────────────────────────────────
        /// <summary>Читабельне представлення фільму для виводу та логування.</summary>
        public override string ToString() =>
            $"[{Genre}] \"{Title}\" ({ReleaseYear}) | {DurationMinutes} хв. | " +
            $"Реж.: {Director} | Рейтинг: {Rating:F1}/10 | Ціна: {BasePrice:C}";

        // ── Equals ─────────────────────────────────────────────────────────
        /// <summary>
        /// Рівність за ідентичністю: два об'єкти Movie рівні,
        /// якщо мають однаковий Id (незалежно від reference).
        /// </summary>
        public bool Equals(Movie? other)
        {
            if (other is null) return false;
            if (ReferenceEquals(this, other)) return true;
            return Id == other.Id;
        }

        public override bool Equals(object? obj) => Equals(obj as Movie);

        // ── GetHashCode ────────────────────────────────────────────────────
        /// <summary>
        /// Хеш-код базується виключно на Id —
        /// незмінному полі, що гарантує стабільність у колекціях.
        /// </summary>
        public override int GetHashCode() => HashCode.Combine(Id);

        // ── Оператори == та != ─────────────────────────────────────────────
        public static bool operator ==(Movie? left, Movie? right) =>
            left is null ? right is null : left.Equals(right);

        public static bool operator !=(Movie? left, Movie? right) => !(left == right);

        // ── IDisposable ────────────────────────────────────────────────────
        private void EnsureNotDisposed() =>
            ObjectDisposedException.ThrowIf(_disposed, this);

        public void Dispose()
        {
            if (!_disposed) _disposed = true;
            GC.SuppressFinalize(this);
        }

        ~Movie() => Dispose();
    }
}
