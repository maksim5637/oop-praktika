using CinemaSystem.Application.Builders;
using CinemaSystem.Application.Decorators;
using CinemaSystem.Application.Handlers;
using CinemaSystem.Domain.Entities;
using CinemaSystem.Domain.Interfaces;

namespace CinemaSystem.Application.Services
{
    /// <summary>
    /// Сервіс бронювання — оркеструє Builder, Decorator та Chain of Responsibility.
    /// 
    /// Потік виконання:
    ///   1. Chain of Responsibility перевіряє запит
    ///   2. Decorator розраховує фінальну ціну зі знижками
    ///   3. Builder збирає замовлення
    /// </summary>
    public sealed class BookingService
    {
        private readonly BookingContext _context;
        private readonly IBookingHandler _validationChain;
        private readonly IPromoCodeService _promoCodeService;

        // In-memory сховища (у реальному проєкті — репозиторії)
        private readonly Dictionary<Guid, Screening> _screenings = new();
        private readonly Dictionary<Guid, Viewer> _viewers = new();
        private readonly List<Order> _orders = new();

        public BookingService()
        {
            _promoCodeService = new DefaultPromoCodeService();

            _context = new BookingContext
            {
                Screenings = _screenings,
                Viewers = _viewers,
                MinTimeBeforeScreening = TimeSpan.FromMinutes(15)
            };

            _validationChain = BookingChainFactory.Build(_context);
        }

        // ── Реєстрація сутностей ──────────────────────────────────────────

        public void RegisterScreening(Screening screening) =>
            _screenings[screening.Id] = screening;

        public void RegisterViewer(Viewer viewer) =>
            _viewers[viewer.Id] = viewer;

        // ── Головний метод бронювання ─────────────────────────────────────

        /// <summary>
        /// Забронювати місця та створити підтверджене замовлення.
        /// </summary>
        /// <param name="viewerId">ID глядача</param>
        /// <param name="seats">Список (сеанс, місце)</param>
        /// <param name="promoCode">Опціональний промо-код</param>
        /// <param name="bonusPointsToUse">Кількість бонусних балів</param>
        public BookingResult Book(
            Guid viewerId,
            IEnumerable<(Guid ScreeningId, Guid SeatId)> seats,
            string? promoCode = null,
            int bonusPointsToUse = 0)
        {
            if (!_viewers.TryGetValue(viewerId, out var viewer))
                return BookingResult.Fail("Глядача не знайдено.");

            var seatList = seats.ToList();
            if (!seatList.Any())
                return BookingResult.Fail("Не вказано жодного місця.");

            // ── 1. Валідація через ланцюг відповідальності ─────────────
            foreach (var (screeningId, seatId) in seatList)
            {
                var request = new BookingRequest(viewerId, screeningId, seatId, DateTime.UtcNow);
                var validation = _validationChain.Handle(request);
                if (!validation.IsValid)
                    return BookingResult.Fail(validation.Message);
            }

            // ── 2. Побудова замовлення через Builder ────────────────────
            var builder = new OrderBuilder(viewer, _promoCodeService);

            foreach (var (screeningId, seatId) in seatList)
            {
                var screening = _screenings[screeningId];
                var seat = screening.Hall.Seats.FirstOrDefault(s => s.Id == seatId);
                if (seat is null) return BookingResult.Fail($"Місце {seatId} не знайдено в залі.");

                builder.AddTicket(screening, seat);
            }

            if (!string.IsNullOrWhiteSpace(promoCode))
                builder.WithPromoCode(promoCode);

            if (bonusPointsToUse > 0)
                builder.WithBonusPoints(bonusPointsToUse);

            var order = builder.Build();

            // ── 3. Розрахунок знижок через Decorator ───────────────────
            // Показуємо розбивку цін із декораторами (для квитання)
            var priceBreakdowns = new List<string>();
            foreach (var ticket in order.Tickets)
            {
                var discounted = DiscountDecoratorFactory.ApplyDiscounts(
                    ticket,
                    viewer.ActiveDiscounts,
                    ticket.Screening.StartTime,
                    0 // бонуси вже враховані в Builder
                );
                priceBreakdowns.Add(discounted.GetDescription());
            }

            // ── 4. Підтвердження замовлення ────────────────────────────
            order.Confirm();
            _orders.Add(order);

            return BookingResult.Ok(order, priceBreakdowns);
        }

        public IReadOnlyList<Order> GetViewerOrders(Guid viewerId) =>
            _orders.Where(o => o.Viewer.Id == viewerId).ToList();
    }

    /// <summary>Результат операції бронювання</summary>
    public sealed class BookingResult
    {
        public bool IsSuccess { get; private init; }
        public string Message { get; private init; } = string.Empty;
        public Order? Order { get; private init; }
        public IReadOnlyList<string> PriceBreakdown { get; private init; } = [];

        private BookingResult() { }

        public static BookingResult Ok(Order order, List<string> breakdown) => new()
        {
            IsSuccess = true,
            Message = "Бронювання успішне!",
            Order = order,
            PriceBreakdown = breakdown
        };

        public static BookingResult Fail(string message) => new()
        {
            IsSuccess = false,
            Message = message
        };

        public override string ToString() =>
            IsSuccess
                ? $"✅ {Message}\n{Order}"
                : $"❌ {Message}";
    }
}
