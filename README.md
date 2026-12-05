# CoffeeLoyaltyBot

Бонусный Telegram-бот для кофейни с интеграцией **Quick Resto**.

Гости видят в боте свой баланс бонусов и историю операций, а если давно не заходили — получают персональную скидку за возвращение. Начисление и списание бонусов идёт штатно на кассе Quick Resto: гость называет номер телефона, бариста находит его карточку.

> **Статус:** MVP в разработке. Подробная архитектура — в [ARCHITECTURE.md](docs/ARCHITECTURE.md), порядок работ — в [ROADMAP.md](docs/ROADMAP.md).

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
| Логи и ошибки | Serilog, Sentry SDK (GlitchTip или Sentry без ПДн) |
| Тесты | xUnit v3, Shouldly, WireMock.Net, Testcontainers |
| CI/CD | GitHub Actions → GHCR → Dokploy |

## Структура

```
CoffeeLoyaltyBot/
├── src/
│   ├── CoffeeLoyaltyBot.Domain/      # сущности и чистые бизнес-правила
│   ├── CoffeeLoyaltyBot.QuickResto/  # клиент Quick Resto API
│   └── CoffeeLoyaltyBot.App/         # хост: Features/, Telegram/, Data/, фоновые задачи, wwwroot/legal
├── tests/
│   ├── CoffeeLoyaltyBot.UnitTests/
│   └── CoffeeLoyaltyBot.IntegrationTests/
├── deploy/relay/                     # Caddy-релей до Telegram Bot API
├── docs/                             # архитектура, ADR, roadmap, соглашения, заметки по API
├── .claude/skills/                   # навыки Claude Code: next-step, check, add-migration и др.
└── CLAUDE.md                         # правила работы для Claude Code
```

Документация проекта:

| Файл | О чём |
|------|-------|
| [ARCHITECTURE.md](docs/ARCHITECTURE.md) | как устроена система |
| [DECISIONS.md](docs/DECISIONS.md) | почему так (ADR) |
| [ROADMAP.md](docs/ROADMAP.md) | план разработки по коммитам и открытые вопросы |
| [CONVENTIONS.md](docs/CONVENTIONS.md) | соглашения по коду и коммитам |
| [GLOSSARY.md](docs/GLOSSARY.md) | термины предметной области |
| [PROGRESS.md](docs/PROGRESS.md) | где остановилась разработка: текущий шаг и принятые решения |
| [CLAUDE.md](CLAUDE.md) | правила работы для Claude Code: план → уточняющие вопросы → маленькие шаги → текст коммита |

## Локальный запуск

### Требования

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- Docker (для PostgreSQL и тестов на Testcontainers)
- Токен бота от [@BotFather](https://t.me/BotFather)
- Доступ к тестовому облаку Quick Resto

### Шаги

1. Создайте `.env` для локального PostgreSQL и задайте в нём `POSTGRES_PASSWORD`:

   ```powershell
   Copy-Item .env.example .env
   ```

   `.env` читает только `docker compose`. Приложение его **не** читает.

2. Поднимите PostgreSQL и дождитесь статуса `healthy`:

   ```powershell
   docker compose up -d
   ```

   ```powershell
   docker compose ps
   ```

   База слушает только `127.0.0.1:5432` (порт меняется через `POSTGRES_PORT`). Данные хранятся в Docker-томе `coffee-loyalty-bot_postgres-data` и переживают перезапуск контейнера. Полный сброс: `docker compose down -v`.

3. Задайте секреты приложения через `dotnet user-secrets`: они хранятся вне репозитория, в `%APPDATA%\Microsoft\UserSecrets`. Строка подключения собирается из значений вашего `.env`:

   ```powershell
   dotnet user-secrets set "ConnectionStrings:Postgres" "Host=localhost;Port=5432;Database=coffee_loyalty;Username=app;Password=<POSTGRES_PASSWORD из .env>" --project src/CoffeeLoyaltyBot.App
   ```

   Без строки подключения приложение не стартует и подскажет, как её задать. Остальные секреты (токен бота, доступ к Quick Resto) появятся на шагах 4.1 и 7.1.

   Инструменты (`dotnet ef`) ставятся из манифеста `dotnet-tools.json`:

   ```powershell
   dotnet tool restore
   ```

   Несекретные настройки (пороги, расписания, размер скидки) — в `src/CoffeeLoyaltyBot.App/appsettings.json`. Локальные переопределения — в `appsettings.Development.json` (не в git); пример с подробными логами — `appsettings.Development.example.json`:

   ```powershell
   Copy-Item src/CoffeeLoyaltyBot.App/appsettings.Development.example.json src/CoffeeLoyaltyBot.App/appsettings.Development.json
   ```

4. Запустите приложение (миграции применяются при старте):

   ```powershell
   dotnet run --project src/CoffeeLoyaltyBot.App
   ```

5. Тесты (интеграционные сами поднимают PostgreSQL в контейнере — нужен запущенный Docker; `docker compose` для них не нужен):

   ```powershell
   dotnet test
   ```

## Развёртывание

Push в `main` → GitHub Actions собирает и тестирует проект, публикует Docker-образ в GHCR и дёргает webhook Dokploy. Приложение работает **строго в одном экземпляре**. Секреты задаются переменными окружения в панели Dokploy. Подробности — в разделе 13 [ARCHITECTURE.md](docs/ARCHITECTURE.md).

## Безопасность

- Секреты никогда не попадают в git: `.env` в `.gitignore`, в репозитории только `.env.example`.
- Персональные данные гостей хранятся только на сервере в РФ.
- В логах нет телефонов и имён, только внутренние id; телефон маскируется (`+7******4567`).
