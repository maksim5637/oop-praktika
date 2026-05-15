// CinemaSystem.Tests — Unit tests (xUnit)
// Примітка: для запуску потрібні пакети xUnit та Microsoft.NET.Test.Sdk
// Запуск: dotnet test (після відновлення NuGet-пакетів)

using CinemaSystem.Application.Builders;
using CinemaSystem.Application.Decorators;
using CinemaSystem.Application.Handlers;
using CinemaSystem.Application.Services;
using CinemaSystem.Domain.Entities;
using CinemaSystem.Domain.Enums;
using CinemaSystem.Domain.Interfaces;

namespace CinemaSystem.Tests
{
    // ── Допоміжна фабрика тестових даних ────────────────────────────────
    internal static class TestDataFactory
    {
        public static Movie CreateMovie(decimal basePrice = 100m) =>
            new("Дюна: Частина Друга", "Продовження епосу Вілнева",
                2024, 165, Genre.SciFi, "Дені Вілнев", basePrice, 8.5);

        public static Hall CreateHall()
        {
            var hall = new Hall("Зал 1 — IMAX");
            for (int row = 1; row <= 5; row++)
                for (int num = 1; num <= 10; num++)
                    hall.AddSeat(new Seat(row, num));
            return hall;
        }

        public static Screening CreateFutureScreening(Movie? movie = null, Hall? hall = null) =>
            new(
                movie ?? CreateMovie(),
                hall ?? CreateHall(),
                DateTime.UtcNow.AddHours(3),
                ScreeningFormat.IMAX
            );

        public static Viewer CreateViewer(bool isStudent = false) =>
            new("Олексій", "Коваленко", "alex@test.ua",
                new DateTime(1995, 5, 15), isStudent);
    }

    // ════════════════════════════════════════════════════════════════════
    // Тести Movie
    // ════════════════════════════════════════════════════════════════════
    public class MovieTests
    {
        [Fact]
        public void Constructor_ValidData_SetsProperties()
        {
            var movie = TestDataFactory.CreateMovie(150m);
            Assert.Equal("Дюна: Частина Друга", movie.Title);
            Assert.Equal(150m, movie.BasePrice);
            Assert.NotEqual(Guid.Empty, movie.Id);
        }

        [Fact]
        public void Constructor_EmptyTitle_ThrowsArgumentException()
        {
            Assert.Throws<ArgumentException>(() =>
                new Movie("  ", "desc", 2024, 120, Genre.Action, "Dir", 100m));
        }

        [Fact]
        public void CopyConstructor_CreatesIndependentCopy()
        {
            var original = TestDataFactory.CreateMovie();
            var copy = new Movie(original);

            Assert.NotEqual(original.Id, copy.Id);     // новий ID
            Assert.Equal(original.Title, copy.Title);  // але ті самі дані
        }

        [Fact]
        public void SoftDelete_SetsIsDeletedAndDeletedAt()
        {
            var movie = TestDataFactory.CreateMovie();
            movie.SoftDelete();

            Assert.True(movie.IsDeleted);
            Assert.NotNull(movie.DeletedAt);
        }

        [Fact]
        public void Dispose_ThenAccess_ThrowsObjectDisposedException()
        {
            var movie = TestDataFactory.CreateMovie();
            movie.Dispose();

            Assert.Throws<ObjectDisposedException>(() => movie.UpdatePrice(200m));
        }
    }

    // ════════════════════════════════════════════════════════════════════
    // Тести Viewer
    // ════════════════════════════════════════════════════════════════════
    public class ViewerTests
    {
        [Fact]
        public void Constructor_ValidData_SetsProperties()
        {
            var viewer = TestDataFactory.CreateViewer();
            Assert.Equal("Олексій", viewer.FirstName);
            Assert.Equal("alex@test.ua", viewer.Email);
        }

        [Fact]
        public void Constructor_Student_HasStudentDiscount()
        {
            var viewer = TestDataFactory.CreateViewer(isStudent: true);
            Assert.Contains(DiscountType.Student, viewer.ActiveDiscounts);
        }

        [Fact]
        public void AddBonusPoints_IncreasesBalance()
        {
            var viewer = TestDataFactory.CreateViewer();
            viewer.AddBonusPoints(100);
            Assert.Equal(100, viewer.BonusPoints);
        }

        [Fact]
        public void SpendBonusPoints_InsufficientBalance_ReturnsFalse()
        {
            var viewer = TestDataFactory.CreateViewer();
            viewer.AddBonusPoints(50);
            bool result = viewer.SpendBonusPoints(100);
            Assert.False(result);
            Assert.Equal(50, viewer.BonusPoints);
        }

        [Fact]
        public void CopyConstructor_CopiesDiscounts()
        {
            var original = TestDataFactory.CreateViewer(isStudent: true);
            var copy = new Viewer(original);
            Assert.Contains(DiscountType.Student, copy.ActiveDiscounts);
        }
    }

    // ════════════════════════════════════════════════════════════════════
    // Тести Decorator
    // ════════════════════════════════════════════════════════════════════
    public class DecoratorTests
    {
        private static Ticket CreateTicket()
        {
            var screening = TestDataFactory.CreateFutureScreening();
            var seat = screening.Hall.Seats.First();
            var viewer = TestDataFactory.CreateViewer();
            return new Ticket(screening, seat, viewer);
        }

        [Fact]
        public void StudentDiscount_Reduces15Percent()
        {
            var ticket = CreateTicket();
            var original = ticket.GetPrice();
            var discounted = new StudentDiscountDecorator(ticket);

            Assert.Equal(Math.Round(original * 0.85m, 2), discounted.GetPrice());
        }

        [Fact]
        public void StackedDecorators_ApplyBothDiscounts()
        {
            var ticket = CreateTicket();
            var original = ticket.GetPrice();

            // Студент + Ранній сеанс — порядок накладання впливає на результат
            IPriceable decorated = new StudentDiscountDecorator(ticket);
            decorated = new EarlyBirdDiscountDecorator(decorated,
                DateTime.Today.AddHours(10)); // 10:00 — ранній сеанс

            var afterStudent = original * (1 - StudentDiscountDecorator.DiscountRate);
            var expected = Math.Round(afterStudent * (1 - EarlyBirdDiscountDecorator.DiscountRate), 2);
            Assert.Equal(expected, decorated.GetPrice());
        }

        [Fact]
        public void LoyaltyDiscount_ReducesByPoints()
        {
            var ticket = CreateTicket();
            var original = ticket.GetPrice();
            var decorated = new LoyaltyDiscountDecorator(ticket, 100); // 100 балів = 10 грн

            Assert.Equal(Math.Max(0, original - 10m), decorated.GetPrice());
        }

        [Fact]
        public void Description_ContainsDiscountInfo()
        {
            var ticket = CreateTicket();
            var decorated = new StudentDiscountDecorator(ticket);
            Assert.Contains("Студент", decorated.GetDescription());
        }
    }

    // ════════════════════════════════════════════════════════════════════
    // Тести Chain of Responsibility
    // ════════════════════════════════════════════════════════════════════
    public class BookingChainTests
    {
        private BookingContext CreateContext(
            Screening? screening = null,
            Viewer? viewer = null,
            HashSet<Guid>? bannedIds = null)
        {
            var s = screening ?? TestDataFactory.CreateFutureScreening();
            var v = viewer ?? TestDataFactory.CreateViewer();
            return new BookingContext
            {
                Screenings = new Dictionary<Guid, Screening> { [s.Id] = s },
                Viewers = new Dictionary<Guid, Viewer> { [v.Id] = v },
                BannedViewerIds = bannedIds ?? new HashSet<Guid>(),
                MinTimeBeforeScreening = TimeSpan.FromMinutes(15)
            };
        }

        [Fact]
        public void ValidRequest_ReturnsSuccess()
        {
            var screening = TestDataFactory.CreateFutureScreening();
            var viewer = TestDataFactory.CreateViewer();
            var seat = screening.Hall.Seats.First();
            var ctx = CreateContext(screening, viewer);
            var chain = BookingChainFactory.Build(ctx);

            var request = new BookingRequest(viewer.Id, screening.Id, seat.Id, DateTime.UtcNow);
            var result = chain.Handle(request);

            Assert.True(result.IsValid);
        }

        [Fact]
        public void UnknownScreening_ReturnsFail()
        {
            var viewer = TestDataFactory.CreateViewer();
            var ctx = CreateContext(viewer: viewer);
            var chain = BookingChainFactory.Build(ctx);

            var request = new BookingRequest(viewer.Id, Guid.NewGuid(), Guid.NewGuid(), DateTime.UtcNow);
            var result = chain.Handle(request);

            Assert.False(result.IsValid);
            Assert.Contains("не знайдено", result.Message);
        }

        [Fact]
        public void BannedViewer_ReturnsFail()
        {
            var screening = TestDataFactory.CreateFutureScreening();
            var viewer = TestDataFactory.CreateViewer();
            var seat = screening.Hall.Seats.First();
            var ctx = CreateContext(screening, viewer, new HashSet<Guid> { viewer.Id });
            var chain = BookingChainFactory.Build(ctx);

            var request = new BookingRequest(viewer.Id, screening.Id, seat.Id, DateTime.UtcNow);
            var result = chain.Handle(request);

            Assert.False(result.IsValid);
            Assert.Contains("заблоковано", result.Message);
        }

        [Fact]
        public void OccupiedSeat_ReturnsFail()
        {
            var screening = TestDataFactory.CreateFutureScreening();
            var viewer = TestDataFactory.CreateViewer();
            var seat = screening.Hall.Seats.First();
            screening.ReserveSeat(seat.Id); // займаємо місце
            var ctx = CreateContext(screening, viewer);
            var chain = BookingChainFactory.Build(ctx);

            var request = new BookingRequest(viewer.Id, screening.Id, seat.Id, DateTime.UtcNow);
            var result = chain.Handle(request);

            Assert.False(result.IsValid);
        }
    }

    // ════════════════════════════════════════════════════════════════════
    // Тести Builder
    // ════════════════════════════════════════════════════════════════════
    public class OrderBuilderTests
    {
        [Fact]
        public void Build_SingleTicket_CreatesOrder()
        {
            var viewer = TestDataFactory.CreateViewer();
            var screening = TestDataFactory.CreateFutureScreening();
            var seat = screening.Hall.Seats.First();

            var order = new OrderBuilder(viewer)
                .AddTicket(screening, seat)
                .Build();

            Assert.Single(order.Tickets);
            Assert.Equal(viewer.Id, order.Viewer.Id);
        }

        [Fact]
        public void Build_EmptyOrder_ThrowsInvalidOperation()
        {
            var viewer = TestDataFactory.CreateViewer();
            var builder = new OrderBuilder(viewer);
            Assert.Throws<InvalidOperationException>(() => builder.Build());
        }

        [Fact]
        public void Build_WithPromoCode_ReducesTotal()
        {
            var viewer = TestDataFactory.CreateViewer();
            var screening = TestDataFactory.CreateFutureScreening();
            var seat = screening.Hall.Seats.First();

            var orderWithoutPromo = new OrderBuilder(viewer)
                .AddTicket(screening, seat)
                .Build();

            // Потрібен новий сеанс, бо місце вже заброньовано
            var screening2 = TestDataFactory.CreateFutureScreening();
            var seat2 = screening2.Hall.Seats.First();

            var orderWithPromo = new OrderBuilder(viewer)
                .AddTicket(screening2, seat2)
                .WithPromoCode("WELCOME10")
                .Build();

            Assert.True(orderWithPromo.TotalAmount < orderWithoutPromo.TotalAmount);
        }

        [Fact]
        public void Reset_AfterBuild_AllowsRebuild()
        {
            var viewer = TestDataFactory.CreateViewer();
            var builder = new OrderBuilder(viewer);

            var screening1 = TestDataFactory.CreateFutureScreening();
            builder.AddTicket(screening1, screening1.Hall.Seats.First()).Build();

            // Після Build builder скинуто — можна будувати новий
            var screening2 = TestDataFactory.CreateFutureScreening();
            var order2 = builder.AddTicket(screening2, screening2.Hall.Seats.First()).Build();
            Assert.Single(order2.Tickets);
        }
    }
}
