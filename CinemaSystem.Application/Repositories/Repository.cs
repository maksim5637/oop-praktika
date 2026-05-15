using CinemaSystem.Domain.Entities;
using CinemaSystem.Domain.Interfaces;

namespace CinemaSystem.Application.Repositories
{
    // ════════════════════════════════════════════════════════════════════
    // ЗАВДАННЯ 5 — Generics, делегати, LINQ
    // ════════════════════════════════════════════════════════════════════

    /// <summary>
    /// Узагальнений репозиторій Repository&lt;T&gt; з where-обмеженням.
    /// T має бути сутністю (IEntity) — гарантує наявність Id.
    /// </summary>
    public class Repository<T> where T : class, IEntity
    {
        private readonly Dictionary<Guid, T> _store = new();

        // ── CRUD ──────────────────────────────────────────────────────────
        public void Add(T entity)
        {
            ArgumentNullException.ThrowIfNull(entity);
            _store[entity.Id] = entity;
        }

        public T? GetById(Guid id) =>
            _store.TryGetValue(id, out var entity) ? entity : null;

        public bool Remove(Guid id) => _store.Remove(id);

        public IReadOnlyCollection<T> GetAll() => _store.Values;

        // ── Методи з делегатами Action / Func ─────────────────────────────

        /// <summary>ForEach — виконує action для кожного елемента.</summary>
        public void ForEach(Action<T> action)
        {
            ArgumentNullException.ThrowIfNull(action);
            foreach (var item in _store.Values)
                action(item);
        }

        /// <summary>Filter — повертає елементи що задовольняють predicate (аналог Where).</summary>
        public IEnumerable<T> Filter(Func<T, bool> predicate)
        {
            ArgumentNullException.ThrowIfNull(predicate);
            return _store.Values.Where(predicate);
        }

        /// <summary>Map — трансформує елементи через selector (аналог Select).</summary>
        public IEnumerable<TResult> Map<TResult>(Func<T, TResult> selector)
        {
            ArgumentNullException.ThrowIfNull(selector);
            return _store.Values.Select(selector);
        }

        /// <summary>Reduce — агрегує елементи через accumulator (аналог Aggregate).</summary>
        public TAccumulate Reduce<TAccumulate>(
            TAccumulate seed,
            Func<TAccumulate, T, TAccumulate> accumulator)
        {
            ArgumentNullException.ThrowIfNull(accumulator);
            return _store.Values.Aggregate(seed, accumulator);
        }

        public int Count => _store.Count;
    }

    // ════════════════════════════════════════════════════════════════════
    // Extension Methods — LINQ-розширення для доменних колекцій
    // ════════════════════════════════════════════════════════════════════

    public static class MovieExtensions
    {
        /// <summary>Фільтрує фільми за жанром.</summary>
        public static IEnumerable<Movie> ByGenre(
            this IEnumerable<Movie> movies,
            Domain.Enums.Genre genre) =>
            movies.Where(m => m.Genre == genre);

        /// <summary>Повертає топ-N фільмів за рейтингом.</summary>
        public static IEnumerable<Movie> TopRated(
            this IEnumerable<Movie> movies, int count = 5) =>
            movies.OrderByDescending(m => m.Rating).Take(count);

        /// <summary>Фільтрує фільми у ціновому діапазоні.</summary>
        public static IEnumerable<Movie> InPriceRange(
            this IEnumerable<Movie> movies,
            decimal min, decimal max) =>
            movies.Where(m => m.BasePrice >= min && m.BasePrice <= max);
    }

    public static class ScreeningExtensions
    {
        /// <summary>Повертає лише активні сеанси на сьогодні.</summary>
        public static IEnumerable<ScreeningBase> TodayActive(
            this IEnumerable<ScreeningBase> screenings) =>
            screenings.Where(s => s.IsActive() &&
                                  s.StartTime.Date == DateTime.Today);

        /// <summary>Повертає сеанси з вільними місцями.</summary>
        public static IEnumerable<ScreeningBase> WithAvailableSeats(
            this IEnumerable<ScreeningBase> screenings) =>
            screenings.Where(s => s.AvailableSeats > 0);
    }

    public static class ViewerExtensions
    {
        /// <summary>Студенти серед глядачів.</summary>
        public static IEnumerable<Viewer> Students(
            this IEnumerable<Viewer> viewers) =>
            viewers.Where(v => v.IsStudent);

        /// <summary>Глядачі з бонусними балами більше threshold.</summary>
        public static IEnumerable<Viewer> WithBonusAbove(
            this IEnumerable<Viewer> viewers, int threshold) =>
            viewers.Where(v => v.BonusPoints > threshold)
                   .OrderByDescending(v => v.BonusPoints);
    }

    // ════════════════════════════════════════════════════════════════════
    // LINQ-запити — демонстраційний сервіс
    // ════════════════════════════════════════════════════════════════════

    /// <summary>
    /// Сервіс звітів — демонструє складні LINQ-запити:
    /// GroupBy, Join, Aggregate, method syntax, query syntax.
    /// </summary>
    public static class ReportService
    {
        /// <summary>Групування фільмів за жанром із кількістю та середньою ціною.</summary>
        public static IEnumerable<(string Genre, int Count, decimal AvgPrice)>
            MoviesByGenre(IEnumerable<Movie> movies) =>
            movies
                .GroupBy(m => m.Genre.ToString())
                .Select(g => (
                    Genre:    g.Key,
                    Count:    g.Count(),
                    AvgPrice: g.Average(m => m.BasePrice)
                ))
                .OrderByDescending(x => x.Count);

        /// <summary>Join: сеанси з інформацією про фільм і кількістю вільних місць.</summary>
        public static IEnumerable<(string Title, DateTime Start, int FreeSeats)>
            ScreeningsWithMovies(
                IEnumerable<ScreeningBase> screenings,
                IEnumerable<Movie> movies) =>
            from s in screenings
            join m in movies on s.Movie.Id equals m.Id
            where s.IsActive() && s.AvailableSeats > 0
            orderby s.StartTime
            select (m.Title, s.StartTime, s.AvailableSeats);

        /// <summary>Aggregate: загальна сума зібраних коштів по замовленнях.</summary>
        public static decimal TotalRevenue(IEnumerable<Order> orders) =>
            orders
                .Where(o => o.Status == Domain.Enums.BookingStatus.Confirmed)
                .Aggregate(0m, (sum, o) => sum + o.TotalAmount);

        /// <summary>GroupBy + Join: кількість замовлень і витрат по глядачах.</summary>
        public static IEnumerable<(string Viewer, int Orders, decimal Spent)>
            SpendingByViewer(IEnumerable<Order> orders) =>
            orders
                .Where(o => o.Status == Domain.Enums.BookingStatus.Confirmed)
                .GroupBy(o => o.Viewer.FullName)
                .Select(g => (
                    Viewer: g.Key,
                    Orders: g.Count(),
                    Spent:  g.Sum(o => o.TotalAmount)
                ))
                .OrderByDescending(x => x.Spent);
    }
}
