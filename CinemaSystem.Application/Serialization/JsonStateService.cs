using System.Text.Json;
using System.Text.Json.Serialization;
using CinemaSystem.Domain.Entities;
using CinemaSystem.Domain.Enums;

namespace CinemaSystem.Application.Serialization
{
    // ════════════════════════════════════════════════════════════════════
    // ЗАВДАННЯ 7 — DTO та серіалізація JSON
    // ════════════════════════════════════════════════════════════════════

    // ── DTO класи ─────────────────────────────────────────────────────

    public record MovieDto(
        Guid   Id,
        string Title,
        string Description,
        int    ReleaseYear,
        int    DurationMinutes,
        string Genre,
        string Director,
        decimal BasePrice,
        double  Rating,
        bool    IsDeleted,
        DateTime CreatedAt
    );

    public record ViewerDto(
        Guid     Id,
        string   FirstName,
        string   LastName,
        string   Email,
        DateTime DateOfBirth,
        int      BonusPoints,
        bool     IsStudent,
        bool     IsMilitary,
        List<string> ActiveDiscounts,
        DateTime CreatedAt
    );

    public record TicketDto(
        Guid    Id,
        Guid    ScreeningId,
        string  MovieTitle,
        int     SeatRow,
        int     SeatNumber,
        string  SeatType,
        string  ViewerName,
        decimal OriginalPrice,
        string  Status,
        string  BookingCode,
        DateTime CreatedAt
    );

    public record OrderDto(
        Guid     Id,
        Guid     ViewerId,
        string   ViewerName,
        List<TicketDto> Tickets,
        decimal  TotalAmount,
        string   Status,
        string?  PromoCode,
        int      BonusPointsUsed,
        int      BonusPointsEarned,
        DateTime CreatedAt,
        DateTime? ConfirmedAt
    );

    // ── Маппер Domain → DTO ───────────────────────────────────────────

    public static class DomainMapper
    {
        public static MovieDto ToDto(Movie m) => new(
            m.Id, m.Title, m.Description, m.ReleaseYear,
            m.DurationMinutes, m.Genre.ToString(), m.Director,
            m.BasePrice, m.Rating, m.IsDeleted, m.CreatedAt
        );

        public static ViewerDto ToDto(Viewer v) => new(
            v.Id, v.FirstName, v.LastName, v.Email,
            v.DateOfBirth, v.BonusPoints, v.IsStudent, v.IsMilitary,
            v.ActiveDiscounts.Select(d => d.ToString()).ToList(),
            v.CreatedAt
        );

        public static TicketDto ToDto(Ticket t) => new(
            t.Id, t.Screening.Id, t.Screening.Movie.Title,
            t.Seat.Row, t.Seat.Number, t.Seat.Type.ToString(),
            t.Viewer.FullName, t.OriginalPrice,
            t.Status.ToString(), t.BookingCode, t.CreatedAt
        );

        public static OrderDto ToDto(Order o) => new(
            o.Id, o.Viewer.Id, o.Viewer.FullName,
            o.Tickets.Select(ToDto).ToList(),
            o.TotalAmount, o.Status.ToString(),
            o.PromoCode, o.BonusPointsUsed, o.BonusPointsEarned,
            o.CreatedAt, o.ConfirmedAt
        );
    }

    // ── Сервіс серіалізації ───────────────────────────────────────────

    /// <summary>Серіалізація та десеріалізація стану системи у JSON.</summary>
    public class JsonStateService
    {
        private static readonly JsonSerializerOptions Options = new()
        {
            WriteIndented        = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
            Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) }
        };

        // ── Серіалізація ──────────────────────────────────────────────
        public string SerializeMovie(Movie movie) =>
            JsonSerializer.Serialize(DomainMapper.ToDto(movie), Options);

        public string SerializeViewer(Viewer viewer) =>
            JsonSerializer.Serialize(DomainMapper.ToDto(viewer), Options);

        public string SerializeOrder(Order order) =>
            JsonSerializer.Serialize(DomainMapper.ToDto(order), Options);

        public string SerializeMovies(IEnumerable<Movie> movies) =>
            JsonSerializer.Serialize(movies.Select(DomainMapper.ToDto), Options);

        // ── Збереження у файл ─────────────────────────────────────────
        public async Task SaveMoviesToFileAsync(
            IEnumerable<Movie> movies, string path)
        {
            var json = SerializeMovies(movies);
            await File.WriteAllTextAsync(path, json);
        }

        // ── Десеріалізація ────────────────────────────────────────────
        public MovieDto? DeserializeMovie(string json) =>
            JsonSerializer.Deserialize<MovieDto>(json, Options);

        public List<MovieDto> DeserializeMovies(string json) =>
            JsonSerializer.Deserialize<List<MovieDto>>(json, Options) ?? new();

        public async Task<List<MovieDto>> LoadMoviesFromFileAsync(string path)
        {
            if (!File.Exists(path)) return new();
            var json = await File.ReadAllTextAsync(path);
            return DeserializeMovies(json);
        }

        // ── Retry policy ──────────────────────────────────────────────
        /// <summary>
        /// Виконати операцію з повторними спробами та
        /// експоненційною затримкою між ними.
        /// </summary>
        public static async Task<T> WithRetryAsync<T>(
            Func<Task<T>> operation,
            int maxAttempts = 3,
            int baseDelayMs = 200)
        {
            for (int attempt = 1; attempt <= maxAttempts; attempt++)
            {
                try
                {
                    return await operation();
                }
                catch (Exception ex) when (attempt < maxAttempts)
                {
                    var delay = baseDelayMs * (int)Math.Pow(2, attempt - 1);
                    Console.WriteLine(
                        $"[Retry] Спроба {attempt}/{maxAttempts} не вдалась: {ex.Message}. " +
                        $"Наступна через {delay} мс.");
                    await Task.Delay(delay);
                }
            }
            // Остання спроба — без перехоплення, помилка піде вище
            return await operation();
        }
    }
}
