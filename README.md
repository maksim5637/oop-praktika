# 🎬 CinemaSystem

Система кінопрокату та онлайн-кінотеатру на **C# / .NET 8**.

## Структура рішення

```
CinemaSystem/
├── CinemaSystem.Domain/          # Доменна модель (сутності, інтерфейси, перерахування)
│   ├── Entities/
│   │   ├── Movie.cs              # Фільм
│   │   ├── Viewer.cs             # Глядач
│   │   ├── Hall.cs               # Зал + Місця (Seat)
│   │   ├── Screening.cs          # Сеанс
│   │   ├── Ticket.cs             # Квиток (IPriceable)
│   │   └── Order.cs              # Замовлення (агрегат)
│   ├── Enums/
│   │   └── Enums.cs              # Genre, TicketStatus, SeatType, DiscountType ...
│   └── Interfaces/
│       └── IInterfaces.cs        # IEntity, ISoftDeletable, IPriceable, IBookingHandler
│
├── CinemaSystem.Application/     # Логіка застосунку + патерни проєктування
│   ├── Builders/
│   │   └── OrderBuilder.cs       # ✦ BUILDER — покрокове формування замовлення
│   ├── Decorators/
│   │   └── TicketPriceDecorator.cs  # ✦ DECORATOR — знижки (Student, Senior, Military …)
│   ├── Handlers/
│   │   └── BookingHandlers.cs    # ✦ CHAIN OF RESPONSIBILITY — валідація бронювання
│   ├── Services/
│   │   └── BookingService.cs     # Сервіс-оркестратор усіх трьох патернів
│   └── Program.cs                # Демо-точка входу
│
└── CinemaSystem.Tests/           # Unit-тести (xUnit)
    └── CinemaSystemTests.cs
```

## Патерни проєктування

### Builder (`OrderBuilder`)
Покрокова побудова об'єкта `Order`:
```csharp
var order = new OrderBuilder(viewer)
    .AddTicket(screening, seat1)
    .AddTicket(screening, seat2)
    .WithPromoCode("SUMMER25")
    .WithBonusPoints(50)
    .Build();
```

### Decorator (`TicketPriceDecorator`)
Динамічне накладання знижок без зміни класу `Ticket`:
```csharp
IPriceable priced = new StudentDiscountDecorator(
                        new EarlyBirdDiscountDecorator(ticket, screeningTime));
Console.WriteLine(priced.GetPrice());   // ціна з двома знижками
```

### Chain of Responsibility (`BookingHandlers`)
Послідовні перевірки запиту на бронювання:
```
ScreeningExistsHandler
  → ScreeningActiveHandler
    → SeatAvailableHandler
      → ViewerNotBannedHandler
        → BookingWindowHandler
```

## Об'єктно-орієнтоване проєктування

| Принцип | Реалізація |
|---|---|
| Інкапсуляція | `private set`, `private init`, внутрішні методи `internal` |
| Спадкування | `TicketPriceDecorator`, `BookingHandlerBase` |
| Поліморфізм | `IPriceable`, `IBookingHandler` |
| SRP | Кожен клас — одна відповідальність |
| OCP | Нові знижки — новий Decorator без зміни існуючого коду |
| LSP | Декоратори взаємозамінні через `IPriceable` |

## Конструктори та lifecycle

Кожна сутність реалізує:
- **Основний конструктор** (`private` — ініціалізує `Id` та `CreatedAt`)
- **Конструктор з параметрами** — основна точка створення
- **Копіювальний конструктор** — глибока копія для `Movie`, `Viewer`, `Hall` тощо
- **`IDisposable` + `~Finalizer`** — `Movie`, `Order`
- **`ISoftDeletable`** — м'яке видалення без фізичного знищення запису

## Запуск

```bash
# Збірка
dotnet build

# Запуск демо
dotnet run --project CinemaSystem.Application

# Тести (після відновлення NuGet)
dotnet test
```

## .gitignore

```
bin/
obj/
*.user
.vs/
*.suo
.DS_Store
```
