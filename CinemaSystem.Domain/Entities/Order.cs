using CinemaSystem.Domain.Enums;
using CinemaSystem.Domain.Interfaces;

namespace CinemaSystem.Domain.Entities
{
    /// <summary>
    /// Замовлення — агрегат квитків одного глядача.
    /// Будується через патерн Builder.
    /// Демонструє: інкапсуляцію, конструктор,
    /// ToString / Equals / GetHashCode, IDisposable.
    /// </summary>
    public sealed class Order : IEntity, IDisposable, IEquatable<Order>
    {
        // ── Приватні поля ────────────────────────────────────────────────
        private readonly List<Ticket> _tickets = new();
        private bool _disposed;

        // ── IEntity ──────────────────────────────────────────────────────
        public Guid Id { get; private init; }
        public DateTime CreatedAt { get; private init; }

        // ── Публічні властивості ──────────────────────────────────────────
        public Viewer Viewer { get; private init; }
        public IReadOnlyList<Ticket> Tickets => _tickets.AsReadOnly();
        public BookingStatus Status { get; private set; }
        public decimal TotalAmount { get; private set; }
        public string? PromoCode { get; private set; }
        public int BonusPointsUsed { get; private set; }
        public int BonusPointsEarned { get; private set; }
        public DateTime? ConfirmedAt { get; private set; }

        // ── Конструктор (internal — лише через Builder) ──────────────────
        internal Order(Viewer viewer)
        {
            Id        = Guid.NewGuid();
            CreatedAt = DateTime.UtcNow;
            Viewer    = viewer ?? throw new ArgumentNullException(nameof(viewer));
            Status    = BookingStatus.Pending;
        }

        // ── Internal методи для Builder ───────────────────────────────────
        internal void AddTicket(Ticket ticket)
        {
            ArgumentNullException.ThrowIfNull(ticket);
            _tickets.Add(ticket);
            RecalculateTotal();
        }

        internal void ApplyPromoCode(string code) => PromoCode = code;

        internal void SetBonusPointsUsed(int points)
        {
            BonusPointsUsed = points;
            RecalculateTotal();
        }

        internal void SetTotalAmount(decimal amount) => TotalAmount = amount;

        // ── Методи домену ──────────────────────────────────────────────────
        public void Confirm()
        {
            EnsureNotDisposed();
            if (Status != BookingStatus.Pending)
                throw new InvalidOperationException("Замовлення вже не в статусі Pending.");
            if (!_tickets.Any())
                throw new InvalidOperationException("Не можна підтвердити порожнє замовлення.");

            foreach (var ticket in _tickets)
                ticket.Confirm();

            BonusPointsEarned = (int)(TotalAmount / 10m);
            Viewer.AddBonusPoints(BonusPointsEarned);

            Status      = BookingStatus.Confirmed;
            ConfirmedAt = DateTime.UtcNow;
        }

        public void Cancel()
        {
            EnsureNotDisposed();
            if (Status == BookingStatus.Cancelled)
                throw new InvalidOperationException("Замовлення вже скасовано.");

            foreach (var ticket in _tickets.Where(t => t.Status != TicketStatus.Used))
                ticket.Cancel();

            Status = BookingStatus.Cancelled;
        }

        // ── ToString ───────────────────────────────────────────────────────
        public override string ToString() =>
            $"Замовлення #{Id.ToString()[..8]} | {Viewer.FullName} | " +
            $"Квитків: {_tickets.Count} | Сума: {TotalAmount:C} | Статус: {Status}";

        // ── Equals ─────────────────────────────────────────────────────────
        public bool Equals(Order? other)
        {
            if (other is null) return false;
            if (ReferenceEquals(this, other)) return true;
            return Id == other.Id;
        }

        public override bool Equals(object? obj) => Equals(obj as Order);

        // ── GetHashCode ────────────────────────────────────────────────────
        public override int GetHashCode() => HashCode.Combine(Id);

        public static bool operator ==(Order? left, Order? right) =>
            left is null ? right is null : left.Equals(right);

        public static bool operator !=(Order? left, Order? right) => !(left == right);

        // ── IDisposable ────────────────────────────────────────────────────
        private void EnsureNotDisposed() =>
            ObjectDisposedException.ThrowIf(_disposed, this);

        public void Dispose()
        {
            if (!_disposed) _disposed = true;
            GC.SuppressFinalize(this);
        }

        ~Order() => Dispose();

        // ── Приватні методи ────────────────────────────────────────────────
        private void RecalculateTotal() =>
            TotalAmount = _tickets.Sum(t => t.GetPrice());
    }
}
