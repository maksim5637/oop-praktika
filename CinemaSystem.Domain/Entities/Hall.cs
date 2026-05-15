using CinemaSystem.Domain.Enums;
using CinemaSystem.Domain.Interfaces;

namespace CinemaSystem.Domain.Entities
{
    /// <summary>
    /// Місце в кінозалі.
    /// Демонструє: інкапсуляцію, три конструктори,
    /// ToString / Equals / GetHashCode.
    /// </summary>
    public sealed class Seat : IEntity, IEquatable<Seat>
    {
        // ── Приватні поля ────────────────────────────────────────────────
        private int _row;
        private int _number;

        // ── IEntity ──────────────────────────────────────────────────────
        public Guid Id { get; private init; }
        public DateTime CreatedAt { get; private init; }

        // ── Публічні властивості з валідацією ────────────────────────────
        public int Row
        {
            get => _row;
            private set => _row = value > 0
                ? value
                : throw new ArgumentOutOfRangeException(nameof(value), "Ряд має бути > 0.");
        }

        public int Number
        {
            get => _number;
            private set => _number = value > 0
                ? value
                : throw new ArgumentOutOfRangeException(nameof(value), "Номер місця має бути > 0.");
        }

        public SeatType Type { get; private init; }
        public bool IsAccessible { get; private init; }

        // ── 1. Основний конструктор (private) ────────────────────────────
        private Seat()
        {
            Id        = Guid.NewGuid();
            CreatedAt = DateTime.UtcNow;
        }

        // ── 2. Конструктор з повними параметрами ─────────────────────────
        public Seat(int row, int number, SeatType type = SeatType.Standard,
                    bool isAccessible = false) : this()
        {
            Row          = row;
            Number       = number;
            Type         = type;
            IsAccessible = isAccessible;
        }

        // ── 3. Конструктор лише з рядом та номером ────────────────────────
        public Seat(int row, int number) : this(row, number, SeatType.Standard) { }

        // ── 4. Копіювальний конструктор ───────────────────────────────────
        public Seat(Seat other) : this()
        {
            ArgumentNullException.ThrowIfNull(other);
            Row          = other.Row;
            Number       = other.Number;
            Type         = other.Type;
            IsAccessible = other.IsAccessible;
        }

        // ── Методи домену ──────────────────────────────────────────────────
        /// <summary>Цінова надбавка залежно від типу місця.</summary>
        public decimal GetPriceMultiplier() => Type switch
        {
            SeatType.Standard => 1.0m,
            SeatType.Premium  => 1.3m,
            SeatType.VIP      => 2.0m,
            SeatType.Loveseat => 1.8m,
            _                 => 1.0m
        };

        // ── ToString ───────────────────────────────────────────────────────
        public override string ToString() =>
            $"Ряд {Row}, Місце {Number} [{Type}]{(IsAccessible ? " ♿" : "")}";

        // ── Equals ─────────────────────────────────────────────────────────
        /// <summary>
        /// Бізнес-рівність: два місця рівні якщо однаковий ряд і номер
        /// (незалежно від Id копій).
        /// </summary>
        public bool Equals(Seat? other)
        {
            if (other is null) return false;
            if (ReferenceEquals(this, other)) return true;
            return Row == other.Row && Number == other.Number && Type == other.Type;
        }

        public override bool Equals(object? obj) => Equals(obj as Seat);

        // ── GetHashCode ────────────────────────────────────────────────────
        public override int GetHashCode() => HashCode.Combine(Row, Number, Type);

        public static bool operator ==(Seat? left, Seat? right) =>
            left is null ? right is null : left.Equals(right);

        public static bool operator !=(Seat? left, Seat? right) => !(left == right);
    }

    // ════════════════════════════════════════════════════════════════════

    /// <summary>
    /// Кінозал — агрегат місць.
    /// Демонструє: інкапсуляцію, конструктори, ToString / Equals / GetHashCode.
    /// </summary>
    public sealed class Hall : IEntity, IEquatable<Hall>
    {
        // ── Приватні поля ────────────────────────────────────────────────
        private string _name = string.Empty;
        private readonly List<Seat> _seats = new();

        // ── IEntity ──────────────────────────────────────────────────────
        public Guid Id { get; private init; }
        public DateTime CreatedAt { get; private init; }

        // ── Публічні властивості ──────────────────────────────────────────
        public string Name
        {
            get => _name;
            private set => _name = !string.IsNullOrWhiteSpace(value)
                ? value.Trim()
                : throw new ArgumentException("Назва залу не може бути порожньою.", nameof(value));
        }

        public int TotalCapacity => _seats.Count;
        public IReadOnlyList<Seat> Seats => _seats.AsReadOnly();

        // ── 1. Основний конструктор (private) ────────────────────────────
        private Hall()
        {
            Id        = Guid.NewGuid();
            CreatedAt = DateTime.UtcNow;
        }

        // ── 2. Конструктор з назвою ───────────────────────────────────────
        public Hall(string name) : this() => Name = name;

        // ── 3. Конструктор з назвою та готовим списком місць ──────────────
        public Hall(string name, IEnumerable<Seat> seats) : this(name)
        {
            ArgumentNullException.ThrowIfNull(seats);
            _seats.AddRange(seats);
        }

        // ── 4. Копіювальний конструктор ───────────────────────────────────
        public Hall(Hall other) : this()
        {
            ArgumentNullException.ThrowIfNull(other);
            Name   = other.Name;
            _seats = other._seats.Select(s => new Seat(s)).ToList();
        }

        // ── Методи домену ──────────────────────────────────────────────────
        public void AddSeat(Seat seat)
        {
            ArgumentNullException.ThrowIfNull(seat);
            _seats.Add(seat);
        }

        public Seat? FindSeat(int row, int number) =>
            _seats.FirstOrDefault(s => s.Row == row && s.Number == number);

        // ── ToString ───────────────────────────────────────────────────────
        public override string ToString() =>
            $"Зал \"{Name}\" | Місць: {TotalCapacity}";

        // ── Equals ─────────────────────────────────────────────────────────
        public bool Equals(Hall? other)
        {
            if (other is null) return false;
            if (ReferenceEquals(this, other)) return true;
            return Id == other.Id;
        }

        public override bool Equals(object? obj) => Equals(obj as Hall);

        // ── GetHashCode ────────────────────────────────────────────────────
        public override int GetHashCode() => HashCode.Combine(Id);

        public static bool operator ==(Hall? left, Hall? right) =>
            left is null ? right is null : left.Equals(right);

        public static bool operator !=(Hall? left, Hall? right) => !(left == right);
    }
}
