using CinemaSystem.Domain.Enums;
using CinemaSystem.Domain.Interfaces;

namespace CinemaSystem.Domain.Entities
{
    /// <summary>
    /// Глядач — користувач системи кінотеатру.
    /// Демонструє: інкапсуляцію, три конструктори,
    /// ToString / Equals / GetHashCode.
    /// </summary>
    public sealed class Viewer : IEntity, ISoftDeletable, IEquatable<Viewer>
    {
        // ── Приватні поля ────────────────────────────────────────────────
        private string _firstName = string.Empty;
        private string _lastName  = string.Empty;
        private string _email     = string.Empty;
        private readonly List<DiscountType> _discounts = new();

        // ── IEntity ──────────────────────────────────────────────────────
        public Guid Id { get; private init; }
        public DateTime CreatedAt { get; private init; }

        // ── ISoftDeletable ───────────────────────────────────────────────
        public bool IsDeleted { get; private set; }
        public DateTime? DeletedAt { get; private set; }

        // ── Публічні властивості з валідацією ────────────────────────────
        public string FirstName
        {
            get => _firstName;
            private set => _firstName = !string.IsNullOrWhiteSpace(value)
                ? value.Trim()
                : throw new ArgumentException("Ім'я не може бути порожнім.", nameof(value));
        }

        public string LastName
        {
            get => _lastName;
            private set => _lastName = !string.IsNullOrWhiteSpace(value)
                ? value.Trim()
                : throw new ArgumentException("Прізвище не може бути порожнім.", nameof(value));
        }

        public string Email
        {
            get => _email;
            private set => _email = IsValidEmail(value)
                ? value.Trim().ToLowerInvariant()
                : throw new ArgumentException("Невірний формат email.", nameof(value));
        }

        public DateTime DateOfBirth { get; private set; }
        public int BonusPoints { get; private set; }
        public bool IsStudent  { get; private set; }
        public bool IsMilitary { get; private set; }

        // ── Обчислювані властивості ───────────────────────────────────────
        public int Age => DateTime.Today.Year - DateOfBirth.Year
            - (DateTime.Today < DateOfBirth.AddYears(DateTime.Today.Year - DateOfBirth.Year) ? 1 : 0);

        public string FullName => $"{FirstName} {LastName}";

        public IReadOnlyList<DiscountType> ActiveDiscounts => _discounts.AsReadOnly();

        // ── 1. Основний конструктор (private) ────────────────────────────
        private Viewer()
        {
            Id        = Guid.NewGuid();
            CreatedAt = DateTime.UtcNow;
        }

        // ── 2. Конструктор з повними параметрами ─────────────────────────
        public Viewer(string firstName, string lastName, string email,
                      DateTime dateOfBirth, bool isStudent = false,
                      bool isMilitary = false) : this()
        {
            FirstName   = firstName;
            LastName    = lastName;
            Email       = email;
            DateOfBirth = dateOfBirth < DateTime.Today
                ? dateOfBirth
                : throw new ArgumentException("Дата народження має бути в минулому.", nameof(dateOfBirth));
            IsStudent  = isStudent;
            IsMilitary = isMilitary;
            InitializeDiscounts();
        }

        // ── 3. Спрощений конструктор (ім'я + email) ───────────────────────
        public Viewer(string firstName, string lastName, string email) : this()
        {
            FirstName   = firstName;
            LastName    = lastName;
            Email       = email;
            DateOfBirth = DateTime.Today.AddYears(-18); // мінімальний вік за замовчуванням
        }

        // ── 4. Копіювальний конструктор ───────────────────────────────────
        public Viewer(Viewer other) : this()
        {
            ArgumentNullException.ThrowIfNull(other);
            FirstName   = other.FirstName;
            LastName    = other.LastName;
            Email       = other.Email;
            DateOfBirth = other.DateOfBirth;
            BonusPoints = other.BonusPoints;
            IsStudent   = other.IsStudent;
            IsMilitary  = other.IsMilitary;
            _discounts  = new List<DiscountType>(other._discounts);
        }

        // ── Методи домену ──────────────────────────────────────────────────
        public void AddBonusPoints(int points)
        {
            if (points <= 0) throw new ArgumentOutOfRangeException(nameof(points));
            BonusPoints += points;
        }

        public bool SpendBonusPoints(int points)
        {
            if (points <= 0 || points > BonusPoints) return false;
            BonusPoints -= points;
            return true;
        }

        public void AddDiscount(DiscountType discount)
        {
            if (!_discounts.Contains(discount))
                _discounts.Add(discount);
        }

        public void SoftDelete()
        {
            IsDeleted = true;
            DeletedAt = DateTime.UtcNow;
        }

        // ── ToString ───────────────────────────────────────────────────────
        /// <summary>Читабельне представлення глядача.</summary>
        public override string ToString() =>
            $"Глядач: {FullName} | Email: {Email} | Вік: {Age} | " +
            $"Бонуси: {BonusPoints} | Знижки: {string.Join(", ", _discounts.Select(d => d.ToString()))}";

        // ── Equals ─────────────────────────────────────────────────────────
        /// <summary>Рівність за Id та Email (бізнес-ідентичність).</summary>
        public bool Equals(Viewer? other)
        {
            if (other is null) return false;
            if (ReferenceEquals(this, other)) return true;
            return Id == other.Id && Email == other.Email;
        }

        public override bool Equals(object? obj) => Equals(obj as Viewer);

        // ── GetHashCode ────────────────────────────────────────────────────
        public override int GetHashCode() => HashCode.Combine(Id, Email);

        // ── Оператори == та != ─────────────────────────────────────────────
        public static bool operator ==(Viewer? left, Viewer? right) =>
            left is null ? right is null : left.Equals(right);

        public static bool operator !=(Viewer? left, Viewer? right) => !(left == right);

        // ── Приватні допоміжні методи ──────────────────────────────────────
        private void InitializeDiscounts()
        {
            if (IsStudent)  _discounts.Add(DiscountType.Student);
            if (IsMilitary) _discounts.Add(DiscountType.Military);
            if (Age >= 60)  _discounts.Add(DiscountType.Senior);
            if (Age < 14)   _discounts.Add(DiscountType.Child);
        }

        private static bool IsValidEmail(string email) =>
            !string.IsNullOrWhiteSpace(email) &&
            email.Contains('@') &&
            email.Contains('.');
    }
}
