namespace CinemaSystem.Domain.Enums
{
    /// <summary>Жанр фільму</summary>
    public enum Genre
    {
        Action,
        Comedy,
        Drama,
        Horror,
        SciFi,
        Animation,
        Documentary,
        Thriller
    }

    /// <summary>Формат перегляду</summary>
    public enum ScreeningFormat
    {
        Standard2D,
        Format3D,
        IMAX,
        DolbyAtmos
    }

    /// <summary>Статус квитка</summary>
    public enum TicketStatus
    {
        Available,
        Reserved,
        Sold,
        Cancelled,
        Used
    }

    /// <summary>Тип місця в залі</summary>
    public enum SeatType
    {
        Standard,
        Premium,
        VIP,
        Loveseat
    }

    /// <summary>Статус бронювання</summary>
    public enum BookingStatus
    {
        Pending,
        Confirmed,
        Cancelled,
        Expired
    }

    /// <summary>Тип знижки</summary>
    public enum DiscountType
    {
        Student,
        Senior,
        Child,
        Military,
        Loyalty,
        Promo
    }
}
