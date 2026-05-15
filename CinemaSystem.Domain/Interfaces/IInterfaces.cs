using CinemaSystem.Domain.Enums;

namespace CinemaSystem.Domain.Interfaces
{
    /// <summary>Базовий інтерфейс для сутностей з ідентифікатором</summary>
    public interface IEntity
    {
        Guid Id { get; }
        DateTime CreatedAt { get; }
    }

    /// <summary>Інтерфейс для сутностей, що підтримують м'яке видалення</summary>
    public interface ISoftDeletable
    {
        bool IsDeleted { get; }
        DateTime? DeletedAt { get; }
        void SoftDelete();
    }

    /// <summary>Інтерфейс для розраховуємих цін (Decorator pattern)</summary>
    public interface IPriceable
    {
        decimal GetPrice();
        string GetDescription();
    }

    /// <summary>Інтерфейс обробника в ланцюгу відповідальності</summary>
    public interface IBookingHandler
    {
        IBookingHandler SetNext(IBookingHandler next);
        BookingValidationResult Handle(BookingRequest request);
    }

    /// <summary>Результат перевірки бронювання</summary>
    public record BookingValidationResult(bool IsValid, string Message = "")
    {
        public static BookingValidationResult Success() => new(true, "OK");
        public static BookingValidationResult Failure(string msg) => new(false, msg);
    }

    /// <summary>Запит на бронювання (DTO для Chain of Responsibility)</summary>
    public record BookingRequest(
        Guid ViewerId,
        Guid ScreeningId,
        Guid SeatId,
        DateTime RequestedAt
    );
}
