# Tour Aggregator

Агрегатор туров и активностей с двух источников:

- [vpoxod.ru](https://www.vpoxod.ru/) — календарь заездов
- [Движение на Восток](https://xn-----7kcgdhiahtc3a6adsa4cs.xn--p1ai/) — объявления HivePress
- [turclub-pik.ru](https://turclub-pik.ru/) — поиск туров (JSON-LD Event)

## Архитектура

```
TourAggregator.Domain          — сущности, контракты
TourAggregator.Application     — use cases (поиск, синхронизация)
TourAggregator.Infrastructure  — MongoDB
TourAggregator.Integration.*   — парсеры внешних сайтов
TourAggregator.API             — REST API по данным из БД
TourAggregator.Worker          — фоновая синхронизация по cron-расписанию
```

## Запуск

1. Поднять MongoDB (`mongodb://localhost:27017`)
2. Worker (парсинг и сохранение):

```bash
dotnet run --project src/TourAggregator.Worker
```

3. API (выдача из БД):

```bash
dotnet run --project src/TourAggregator.API
```

## API

`GET /api/tours` — поиск с фильтрами:

| Параметр | Описание |
|----------|----------|
| `activityDateFrom` | Начало диапазона дат события (`yyyy-MM-dd`) |
| `activityDateTo` | Конец диапазона дат события |
| `durationNights` | Количество ночей |
| `activityType` | Вид активности |
| `startLocation` | Место старта (подстрока) |
| `destinationLocation` | Целевое место (подстрока, опционально) |

В ответе каждого тура есть `sourceUrl` — прямая ссылка на событие на сайте-источнике.

`GET /api/tours/activity-types` — справочник типов активностей по источникам.

Пример:

```
GET /api/tours?activityDateFrom=2026-06-12&activityDateTo=2026-06-20&durationNights=2&activityType=Водный&startLocation=Петербург
```

## Конфигурация

`appsettings.json` в API и Worker:

- `Worker` — расписание синхронизации (`CronExpression`, `RunOnStartup`)
- `MongoDb` — подключение к MongoDB
- `Integrations:Vpoxod` — лимиты парсинга vpoxod.ru
- `Integrations:Vostok` — лимиты парсинга «Движение на Восток»
