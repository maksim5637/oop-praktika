using CinemaSystem.Domain.Entities;
using CinemaSystem.Domain.Interfaces;

namespace CinemaSystem.Application.Handlers
{
    /// <summary>
    /// Базовий абстрактний обробник у ланцюгу відповідальності.
    /// 
    /// Chain of Responsibility — кожна ланка перевіряє свою умову;
    /// якщо перевірка пройшла — передає запит далі по ланцюгу.
    /// 
    /// Ланцюг:
    ///   ScreeningExistsHandler
    ///     → ScreeningActiveHandler
    ///       → SeatAvailableHandler
    ///         → ViewerNotBannedHandler
    ///           → BookingWindowHandler
    /// </summary>
    public abstract class BookingHandlerBase : IBookingHandler
    {
        private IBookingHandler? _next;

        public IBookingHandler SetNext(IBookingHandler next)
        {
            _next = next;
            return next; // дозволяє ланцюгове налаштування
        }

        public BookingValidationResult Handle(BookingRequest request)
        {
            var result = Validate(request);
            if (!result.IsValid) return result;

            return _next?.Handle(request) ?? BookingValidationResult.Success();
        }

        /// <summary>Конкретна перевірка цієї ланки</summary>
        protected abstract BookingValidationResult Validate(BookingRequest request);
    }

    // ── Контекст для ланцюга (репозиторії/сервіси) ──────────────────────

    /// <summary>Контекст даних для обробників</summary>
    public sealed class BookingContext
    {
        public IReadOnlyDictionary<Guid, Screening> Screenings { get; init; } = new Dictionary<Guid, Screening>();
        public IReadOnlyDictionary<Guid, Viewer> Viewers { get; init; } = new Dictionary<Guid, Viewer>();
        public IReadOnlySet<Guid> BannedViewerIds { get; init; } = new HashSet<Guid>();
        public TimeSpan MinTimeBeforeScreening { get; init; } = TimeSpan.FromMinutes(15);
    }

    // ── Конкретні обробники ──────────────────────────────────────────────

    /// <summary>1. Перевірка існування сеансу</summary>
    public sealed class ScreeningExistsHandler : BookingHandlerBase
    {
        private readonly BookingContext _context;

        public ScreeningExistsHandler(BookingContext context)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
        }

        protected override BookingValidationResult Validate(BookingRequest request)
        {
            return _context.Screenings.ContainsKey(request.ScreeningId)
                ? BookingValidationResult.Success()
                : BookingValidationResult.Failure($"Сеанс {request.ScreeningId} не знайдено.");
        }
    }

    /// <summary>2. Перевірка активності сеансу</summary>
    public sealed class ScreeningActiveHandler : BookingHandlerBase
    {
        private readonly BookingContext _context;

        public ScreeningActiveHandler(BookingContext context)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
        }

        protected override BookingValidationResult Validate(BookingRequest request)
        {
            var screening = _context.Screenings[request.ScreeningId];
            if (!screening.IsActive)
                return BookingValidationResult.Failure("Сеанс скасовано або завершено.");
            if (screening.IsDeleted)
                return BookingValidationResult.Failure("Сеанс видалено з системи.");
            return BookingValidationResult.Success();
        }
    }

    /// <summary>3. Перевірка доступності місця</summary>
    public sealed class SeatAvailableHandler : BookingHandlerBase
    {
        private readonly BookingContext _context;

        public SeatAvailableHandler(BookingContext context)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
        }

        protected override BookingValidationResult Validate(BookingRequest request)
        {
            var screening = _context.Screenings[request.ScreeningId];

            if (!screening.IsSeatAvailable(request.SeatId))
                return BookingValidationResult.Failure("Обране місце вже заброньоване.");

            if (screening.AvailableSeats == 0)
                return BookingValidationResult.Failure("На цей сеанс більше немає вільних місць.");

            return BookingValidationResult.Success();
        }
    }

    /// <summary>4. Перевірка, що глядач не заблокований</summary>
    public sealed class ViewerNotBannedHandler : BookingHandlerBase
    {
        private readonly BookingContext _context;

        public ViewerNotBannedHandler(BookingContext context)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
        }

        protected override BookingValidationResult Validate(BookingRequest request)
        {
            if (!_context.Viewers.TryGetValue(request.ViewerId, out var viewer))
                return BookingValidationResult.Failure("Глядача не знайдено в системі.");

            if (viewer.IsDeleted)
                return BookingValidationResult.Failure("Акаунт глядача видалено.");

            if (_context.BannedViewerIds.Contains(request.ViewerId))
                return BookingValidationResult.Failure("Акаунт глядача заблоковано.");

            return BookingValidationResult.Success();
        }
    }

    /// <summary>5. Перевірка вікна бронювання (не пізніше ніж за N хвилин до початку)</summary>
    public sealed class BookingWindowHandler : BookingHandlerBase
    {
        private readonly BookingContext _context;

        public BookingWindowHandler(BookingContext context)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
        }

        protected override BookingValidationResult Validate(BookingRequest request)
        {
            var screening = _context.Screenings[request.ScreeningId];
            var timeUntilScreening = screening.StartTime - request.RequestedAt;

            if (timeUntilScreening < _context.MinTimeBeforeScreening)
                return BookingValidationResult.Failure(
                    $"Бронювання закрито. Сеанс починається менш ніж за " +
                    $"{_context.MinTimeBeforeScreening.TotalMinutes} хв.");

            return BookingValidationResult.Success();
        }
    }

    // ── Фабричний метод для побудови ланцюга ─────────────────────────────

    /// <summary>Збирає повний ланцюг перевірок бронювання</summary>
    public static class BookingChainFactory
    {
        public static IBookingHandler Build(BookingContext context)
        {
            var screeningExists  = new ScreeningExistsHandler(context);
            var screeningActive  = new ScreeningActiveHandler(context);
            var seatAvailable    = new SeatAvailableHandler(context);
            var viewerNotBanned  = new ViewerNotBannedHandler(context);
            var bookingWindow    = new BookingWindowHandler(context);

            // Налаштовуємо ланцюг через SetNext (повертає наступний — зручне ланцюгування)
            screeningExists
                .SetNext(screeningActive)
                .SetNext(seatAvailable)
                .SetNext(viewerNotBanned)
                .SetNext(bookingWindow);

            return screeningExists; // повертаємо першу ланку
        }
    }
}
