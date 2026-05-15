using CinemaSystem.Domain.Enums;
using CinemaSystem.Domain.Interfaces;

namespace CinemaSystem.Application.Decorators
{
    /// <summary>
    /// Decorator — базовий абстрактний клас для розширення IPriceable.
    /// 
    /// Патерн Decorator дозволяє динамічно накладати знижки та бонуси
    /// поверх базової ціни квитка без зміни самого класу Ticket.
    /// 
    /// Приклад:
    ///   IPriceable priced = new StudentDiscountDecorator(
    ///                           new LoyaltyBonusDecorator(ticket));
    ///   Console.WriteLine(priced.GetPrice());   // ціна з двома знижками
    /// </summary>
    public abstract class TicketPriceDecorator : IPriceable
    {
        protected readonly IPriceable _inner;

        protected TicketPriceDecorator(IPriceable inner)
        {
            _inner = inner ?? throw new ArgumentNullException(nameof(inner));
        }

        public abstract decimal GetPrice();
        public abstract string GetDescription();
    }

    // ── Конкретні декоратори знижок ──────────────────────────────────────

    /// <summary>Студентська знижка 15 %</summary>
    public sealed class StudentDiscountDecorator : TicketPriceDecorator
    {
        public const decimal DiscountRate = 0.15m;

        public StudentDiscountDecorator(IPriceable inner) : base(inner) { }

        public override decimal GetPrice() =>
            Math.Round(_inner.GetPrice() * (1 - DiscountRate), 2);

        public override string GetDescription() =>
            _inner.GetDescription() + $" [Студент −{DiscountRate:P0}]";
    }

    /// <summary>Знижка для пенсіонерів 20 %</summary>
    public sealed class SeniorDiscountDecorator : TicketPriceDecorator
    {
        public const decimal DiscountRate = 0.20m;

        public SeniorDiscountDecorator(IPriceable inner) : base(inner) { }

        public override decimal GetPrice() =>
            Math.Round(_inner.GetPrice() * (1 - DiscountRate), 2);

        public override string GetDescription() =>
            _inner.GetDescription() + $" [Пенсіонер −{DiscountRate:P0}]";
    }

    /// <summary>Дитяча знижка 50 %</summary>
    public sealed class ChildDiscountDecorator : TicketPriceDecorator
    {
        public const decimal DiscountRate = 0.50m;

        public ChildDiscountDecorator(IPriceable inner) : base(inner) { }

        public override decimal GetPrice() =>
            Math.Round(_inner.GetPrice() * (1 - DiscountRate), 2);

        public override string GetDescription() =>
            _inner.GetDescription() + $" [Дитячий −{DiscountRate:P0}]";
    }

    /// <summary>Військова знижка 25 %</summary>
    public sealed class MilitaryDiscountDecorator : TicketPriceDecorator
    {
        public const decimal DiscountRate = 0.25m;

        public MilitaryDiscountDecorator(IPriceable inner) : base(inner) { }

        public override decimal GetPrice() =>
            Math.Round(_inner.GetPrice() * (1 - DiscountRate), 2);

        public override string GetDescription() =>
            _inner.GetDescription() + $" [Військовий −{DiscountRate:P0}]";
    }

    /// <summary>Знижка за лояльність (кількість балів)</summary>
    public sealed class LoyaltyDiscountDecorator : TicketPriceDecorator
    {
        private readonly decimal _discountAmount;

        public LoyaltyDiscountDecorator(IPriceable inner, int bonusPoints) : base(inner)
        {
            // 1 бонусний бал = 0.10 грн знижки
            _discountAmount = Math.Max(0, bonusPoints * 0.10m);
        }

        public override decimal GetPrice() =>
            Math.Max(0, Math.Round(_inner.GetPrice() - _discountAmount, 2));

        public override string GetDescription() =>
            _inner.GetDescription() + $" [Бонуси −{_discountAmount:C}]";
    }

    /// <summary>Знижка за ранній сеанс (до 12:00) — 10 %</summary>
    public sealed class EarlyBirdDiscountDecorator : TicketPriceDecorator
    {
        public const decimal DiscountRate = 0.10m;
        private readonly bool _applicable;

        public EarlyBirdDiscountDecorator(IPriceable inner, DateTime screeningTime) : base(inner)
        {
            _applicable = screeningTime.Hour < 12;
        }

        public override decimal GetPrice() =>
            _applicable
                ? Math.Round(_inner.GetPrice() * (1 - DiscountRate), 2)
                : _inner.GetPrice();

        public override string GetDescription() =>
            _applicable
                ? _inner.GetDescription() + $" [Ранній сеанс −{DiscountRate:P0}]"
                : _inner.GetDescription();
    }

    // ── Фабричний метод для застосування знижок ──────────────────────────

    /// <summary>
    /// Фабрика декораторів — автоматично накладає знижки
    /// залежно від профілю глядача.
    /// </summary>
    public static class DiscountDecoratorFactory
    {
        public static IPriceable ApplyDiscounts(
            IPriceable priceable,
            IEnumerable<DiscountType> discounts,
            DateTime screeningTime,
            int bonusPointsToUse = 0)
        {
            // Ранній сеанс — завжди перевіряємо
            priceable = new EarlyBirdDiscountDecorator(priceable, screeningTime);

            foreach (var discount in discounts)
            {
                priceable = discount switch
                {
                    DiscountType.Student  => new StudentDiscountDecorator(priceable),
                    DiscountType.Senior   => new SeniorDiscountDecorator(priceable),
                    DiscountType.Child    => new ChildDiscountDecorator(priceable),
                    DiscountType.Military => new MilitaryDiscountDecorator(priceable),
                    _                    => priceable
                };
            }

            if (bonusPointsToUse > 0)
                priceable = new LoyaltyDiscountDecorator(priceable, bonusPointsToUse);

            return priceable;
        }
    }
}
