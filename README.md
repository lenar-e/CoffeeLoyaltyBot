# CoffeeLoyaltyBot

Бонусный Telegram-бот для кофейни с интеграцией **Quick Resto**.

Гости видят в боте свой баланс бонусов и историю операций, а если давно не заходили — получают персональную скидку за возвращение. Начисление и списание бонусов идёт штатно на кассе Quick Resto: гость называет номер телефона, бариста находит его карточку.

> **Статус:** MVP в разработке. Подробная архитектура — в [ARCHITECTURE.md](ARCHITECTURE.md), порядок работ и статус фич — в `ROADMAP.md`.

## Возможности

- **Регистрация по QR-коду** на стойке: гость делится контактом и даёт согласия.
- **Привязка к Quick Resto по телефону**: бот находит существующего клиента или создаёт нового.
- **Баланс и операции**: регулярная синхронизация чеков и бонусных операций (только для гостей из бота).
- **Скидка за возвращение**: бот замечает гостей, которые давно не заходили, и отправляет им персональное предложение (только при согласии на рекламу).
- **Еженедельный отчёт** владельцу кофейни.
- **152-ФЗ и 38-ФЗ**: отдельные согласия на обработку ПДн и на рекламу, отписка `/stop`, удаление данных `/delete`, логи без персональных данных.

## Технологии

| Слой | Выбор |
|------|-------|
| Платформа | .NET 10, ASP.NET Core |
| Telegram | Telegram.Bot (long polling через релей) |
| База данных | PostgreSQL 16, EF Core + Npgsql |
| Фоновые задачи | `BackgroundService`, `PeriodicTimer`, `Channels` |
| HTTP к Quick Resto | типизированный HttpClient + Microsoft.Extensions.Http.Resilience |
| Телефоны | libphonenumber-csharp |
| Логи и ошибки | Serilog, Sentry |
| Тесты | xUnit, FluentAssertions, WireMock.Net, Testcontainers |
| CI/CD | GitHub Actions → GHCR → Dokploy |

## Структура

```
CoffeeLoyaltyBot/
├── src/CoffeeLoyaltyBot/
│   ├── Bot/            # long polling, обработка команд, клавиатуры, тексты
│   ├── Services/       # бизнес-логика: регистрация, бонусы, синхронизация, скидки
│   ├── Integrations/   # клиент Quick Resto
│   ├── Jobs/           # фоновые задачи
│   ├── Models/ Data/   # сущности, DbContext, миграции
│   ├── Options/        # типизированные настройки
│   └── wwwroot/legal/  # политика, согласия, правила программы
├── tests/CoffeeLoyaltyBot.Tests/
├── deploy/relay/       # Caddy-релей до Telegram Bot API
└── docs/               # справочник по API Quick Resto
```

## Локальный запуск

### Требования

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- Docker (для PostgreSQL и тестов на Testcontainers)
- Токен бота от [@BotFather](https://t.me/BotFather)
- Доступ к тестовому облаку Quick Resto

### Шаги

1. Скопируйте пример переменных окружения и заполните секреты:

   ```powershell
   Copy-Item .env.example .env
   ```

   | Переменная | Описание |
   |------------|----------|
   | `ConnectionStrings__Postgres` | Строка подключения к PostgreSQL |
   | `Telegram__BotToken` | Токен бота |
   | `QuickResto__Layer` / `__Login` / `__Password` | Доступ к API Quick Resto |
   | `Sentry__Dsn` | DSN Sentry (необязательно локально) |

   Несекретные настройки (пороги, расписания, размер скидки) — в `src/CoffeeLoyaltyBot/appsettings.json`.

2. Поднимите PostgreSQL:

   ```powershell
   docker compose up -d
   ```

3. Запустите приложение (миграции применяются при старте):

   ```powershell
   dotnet run --project src/CoffeeLoyaltyBot
   ```

4. Тесты:

   ```powershell
   dotnet test
   ```

## Развёртывание

Push в `main` → GitHub Actions собирает и тестирует проект, публикует Docker-образ в GHCR и дёргает webhook Dokploy. Приложение работает **строго в одном экземпляре**. Секреты задаются переменными окружения в панели Dokploy. Подробности — в разделе 7 [ARCHITECTURE.md](ARCHITECTURE.md).

## Безопасность

- Секреты никогда не попадают в git: `.env` в `.gitignore`, в репозитории только `.env.example`.
- Персональные данные гостей хранятся только на сервере в РФ.
- В логах нет телефонов и имён, только внутренние id; телефон маскируется (`+7******4567`).
