using CinemaSystem.Domain.Entities;
using CinemaSystem.Domain.Interfaces;

namespace CinemaSystem.Application.Builders
{
    /// <summary>
    /// Інтерфейс будівника замовлення.
    /// </summary>
    public interface IOrderBuilder
    {
        IOrderBuilder AddTicket(Screening screening, Seat seat);
        IOrderBuilder WithPromoCode(string promoCode);
        IOrderBuilder WithBonusPoints(int points);
        Order Build();
        void Reset();
    }

    /// <summary>
    /// Builder — покроковий конструктор замовлення.
    /// 
    /// Патерн Builder дозволяє відокремити конструювання складного об'єкта
    /// (Order з кількома квитками, промо-кодами, бонусами) від його подання.
    /// 
    /// Використання:
    ///   var order = new OrderBuilder(viewer)
    ///       .AddTicket(screening1, seat1)
    ///       .AddTicket(screening1, seat2)
    ///       .WithPromoCode("SUMMER25")
    ///       .WithBonusPoints(50)
    ///       .Build();
    /// </summary>
    public sealed class OrderBuilder : IOrderBuilder
    {
        private readonly Viewer _viewer;
        private Order _order;
        private readonly List<(Screening Screening, Seat Seat)> _items = new();
        private string? _promoCode;
        private int _bonusPoints;
        private readonly IPromoCodeService _promoCodeService;

        public OrderBuilder(Viewer viewer, IPromoCodeService? promoCodeService = null)
        {
            _viewer = viewer ?? throw new ArgumentNullException(nameof(viewer));
            _promoCodeService = promoCodeService ?? new DefaultPromoCodeService();
            _order = new Order(_viewer);
        }

        /// <summary>Додати квиток до замовлення</summary>
        public IOrderBuilder AddTicket(Screening screening, Seat seat)
        {
            ArgumentNullException.ThrowIfNull(screening);
            ArgumentNullException.ThrowIfNull(seat);

            if (!screening.IsSeatAvailable(seat.Id))
                throw new InvalidOperationException(
                    $"Місце {seat} на сеанс \"{screening.Movie.Title}\" вже заброньоване.");

            _items.Add((screening, seat));
            return this;
        }

        /// <summary>Застосувати промо-код</summary>
        public IOrderBuilder WithPromoCode(string promoCode)
        {
            if (!string.IsNullOrWhiteSpace(promoCode))
                _promoCode = promoCode.Trim().ToUpperInvariant();
            return this;
        }

        /// <summary>Використати бонусні бали</summary>
        public IOrderBuilder WithBonusPoints(int points)
        {
            if (points < 0) throw new ArgumentOutOfRangeException(nameof(points));
            _bonusPoints = points;
            return this;
        }

        /// <summary>
        /// Побудувати замовлення.
        /// Після Build() builder автоматично скидається для повторного використання.
        /// </summary>
        public Order Build()
        {
            if (!_items.Any())
                throw new InvalidOperationException("Неможливо створити порожнє замовлення.");

            // 1. Резервуємо місця та створюємо квитки
            foreach (var (screening, seat) in _items)
            {
                screening.ReserveSeat(seat.Id);
                var ticket = new Ticket(screening, seat, _viewer);
                _order.AddTicket(ticket);
            }

            // 2. Застосовуємо промо-код
            if (_promoCode != null)
            {
                _order.ApplyPromoCode(_promoCode);
                decimal promoDiscount = _promoCodeService.GetDiscount(_promoCode);
                decimal discounted = _order.TotalAmount * (1 - promoDiscount);
                _order.SetTotalAmount(discounted);
            }

            // 3. Застосовуємо бонусні бали (1 бал = 0.10 грн)
            if (_bonusPoints > 0)
            {
                int usablePoints = Math.Min(_bonusPoints, _viewer.BonusPoints);
                decimal bonusDiscount = usablePoints * 0.10m;
                decimal afterBonus = Math.Max(0, _order.TotalAmount - bonusDiscount);
                _order.SetBonusPointsUsed(usablePoints);
                _order.SetTotalAmount(afterBonus);
            }

            var result = _order;
            Reset(); // готуємо builder до наступного використання
            return result;
        }

        /// <summary>Скинути стан builder</summary>
        public void Reset()
        {
            _order = new Order(_viewer);
            _items.Clear();
            _promoCode = null;
            _bonusPoints = 0;
        }
    }

    // ── Сервіс промо-кодів (спрощена реалізація) ────────────────────────

    public interface IPromoCodeService
    {
        decimal GetDiscount(string promoCode);
        bool IsValid(string promoCode);
    }

    public sealed class DefaultPromoCodeService : IPromoCodeService
    {
        private static readonly Dictionary<string, decimal> _codes = new()
        {
            ["WELCOME10"] = 0.10m,
            ["SUMMER25"]  = 0.25m,
            ["VIP50"]     = 0.50m,
            ["STUDENT15"] = 0.15m,
        };

        public decimal GetDiscount(string promoCode) =>
            _codes.TryGetValue(promoCode, out var d) ? d : 0m;

        public bool IsValid(string promoCode) =>
            _codes.ContainsKey(promoCode);
    }
}
