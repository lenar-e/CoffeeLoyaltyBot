# Roadmap: план разработки по коммитам

Каждый шаг — **один коммит**: небольшая логически завершённая фича на несколько файлов. После каждого шага решение собирается, тесты зелёные.

Формат шага:
- **Цель** — что делаем и зачем.
- **Файлы** — что создаём или меняем (путь от корня, `App/` = `src/CoffeeLoyaltyBot.App/`, `Domain/` = `src/CoffeeLoyaltyBot.Domain/`, `QuickResto/` = `src/CoffeeLoyaltyBot.QuickResto/`).
- **Коммит** — сообщение коммита (см. `CONVENTIONS.md`, раздел 9).
- **Обратить внимание** — на чём учимся и где обычно ошибаются.

Статус: `[ ]` — не начато, `[x]` — готово. Отмечаем в том же коммите, которым завершаем шаг.

> Шаги внутри этапа идут строго по порядку. Этап 7 (исследование Quick Resto API) **можно и нужно начать параллельно с этапами 1–5**, как только появится доступ к тестовому облаку: от его результатов зависят модель чеков и операций (этап 9) и механика скидки (этап 11).

---

## Карта этапов

| Этап | Результат | Шагов |
|------|-----------|-------|
| 0. Фундамент | solution собирается, CI зелёный | 6 |
| 1. Домен: гость | `PhoneNumber`, `Guest`, `Consent` с тестами | 2 |
| 2. База данных | PostgreSQL, первая миграция, интеграционные тесты | 5 |
| 3. Сквозные вещи | настройки, логи, время | 3 |
| 4. Каркас бота | бот отвечает на `/start` и `/help` через релей | 4 |
| 5. Walking skeleton | приложение живёт на сервере, деплой по push | 4 |
| 6. Регистрация (локально) | согласия, контакт, гость в БД | 4 |
| 7. Клиент Quick Resto | исследование API, клиент с устойчивостью | 5 |
| 8. Регистрация + Quick Resto | привязка к клиенту, фоновые повторы, алерты | 3 |
| 9. Баланс и синхронизация | баланс, чеки, операции, история | 7 |
| 10. Приватность | `/stop`, `/delete`, очистка | 2 |
| 11. Возврат гостей | правило «уснул», предложения, скидки, атрибуция | 9 |
| 12. Отчёт и мониторинг | еженедельный отчёт, health, алерты | 3 |
| 13. Подготовка к запуску | трекер ошибок, бэкапы, юр. документы, чек-лист | 3 |

**MVP готов** после этапа 13. Первый полезный для гостей релиз (регистрация + баланс) — после этапа 9.

---

## Этап 0. Фундамент

### [x] 0.1. Убрать файлы IDE из git
- **Цель:** `.idea/` уже в `.gitignore`, но был закоммичен раньше. Убираем из индекса, оставляя на диске.
- **Файлы:** `.idea/*` (удаление из индекса: `git rm -r --cached .idea`).
- **Коммит:** `chore: stop tracking IDE files`
- **Обратить внимание:** `.gitignore` не действует на уже отслеживаемые файлы. Это частая причина, почему «игнор не работает».

### [x] 0.2. Единые переводы строк
- **Цель:** хранить текстовые файлы в репозитории с переводами строк LF, независимо от ОС и настройки `core.autocrlf`. Иначе возможны лишние диффы и сломанные shell-скрипты в Docker и CI на Linux.
- **Файлы:** `.gitattributes` (`git add --renormalize .` ничего не изменил — все файлы уже были в LF).
- **Коммит:** `chore: normalize line endings with gitattributes`
- **Обратить внимание:** `* text=auto eol=lf` и исключения: `*.cmd`/`*.bat` — CRLF, бинарные (`*.png`, `*.ico`, `*.pfx`…) — `binary`. Решение solution — `.slnx` (XML), ему CRLF не нужен. Делаем до появления кода, пока перенормализация почти ничего не меняет. `.gitattributes` важнее `core.autocrlf`: правило лежит в репозитории и одинаково у всех.

### [x] 0.3. Solution и пустой веб-хост
- **Цель:** минимальное приложение, которое запускается и отвечает на `/health/live`.
- **Файлы:** `global.json`, `CoffeeLoyaltyBot.slnx`, `App/CoffeeLoyaltyBot.App.csproj`, `App/Program.cs`, `App/appsettings.json`, `App/Properties/launchSettings.json` (`appsettings.Development.json` из шаблона остаётся локальным — он в `.gitignore`; пример для репозитория появится в шаге 3.1).
- **Коммит:** `chore: create solution and web host`
- **Обратить внимание:** `global.json` фиксирует версию SDK, чтобы у всех и в CI была одна. `.slnx` — новый XML-формат solution (по умолчанию в .NET 10), читается и мержится легче старого `.sln`. Начинаем с `WebApplication.CreateBuilder` — это даёт DI, конфигурацию, логирование и HTTP для `/health`.

### [x] 0.4. Общие настройки сборки
- **Цель:** единые правила для всех проектов: target framework, nullable, анализаторы, предупреждения как ошибки, централизованные версии пакетов, стиль кода.
- **Файлы:** `Directory.Build.props`, `Directory.Packages.props`, `.editorconfig`, `App/CoffeeLoyaltyBot.App.csproj` (убрать дублирующиеся свойства), `CoffeeLoyaltyBot.slnx` (общие файлы — в Solution Items).
- **Коммит:** `build: add shared build settings and central package management`
- **Обратить внимание:** `Directory.Build.props` автоматически подключается ко всем `.csproj` ниже по дереву. `TreatWarningsAsErrors` с первого дня — потом включить его на живом проекте больно. В `.editorconfig` фиксируем file-scoped namespaces, `var`, `_camelCase` для полей и `end_of_line = lf` (в пару к `.gitattributes` из шага 0.2: IDE сразу создаёт файлы с LF). Встроенные анализаторы `latest-recommended` + `EnforceCodeStyleInBuild`; чтобы правила именования (IDE1006) и неиспользуемые using (IDE0005) проверялись при сборке, нужны `dotnet_diagnostic.IDE1006.severity` и `GenerateDocumentationFile`.

### [x] 0.5. Проекты Domain, QuickResto и тестовые
- **Цель:** скелет всех проектов и ссылок между ними, чтобы правила зависимостей начали работать сразу.
- **Файлы:** `Domain/CoffeeLoyaltyBot.Domain.csproj`, `QuickResto/CoffeeLoyaltyBot.QuickResto.csproj`, `tests/CoffeeLoyaltyBot.UnitTests/*.csproj`, `tests/CoffeeLoyaltyBot.IntegrationTests/*.csproj`, `tests/Directory.Build.props` (общие настройки и пакеты тестов), `tests/.editorconfig`, `App/CoffeeLoyaltyBot.App.csproj` (ссылки на Domain и QuickResto), `global.json` (запуск тестов через Microsoft Testing Platform, ADR-025), `CoffeeLoyaltyBot.slnx`, `Directory.Packages.props` (xUnit v3, Shouldly).
- **Коммит:** `chore: add domain, quick resto and test projects`
- **Обратить внимание:** правило `.editorconfig` «async-методы с суффиксом `Async`» конфликтует с именами тестов `Method_Condition_ExpectedResult` — в `tests/.editorconfig` отключить его для тестов (и при необходимости CA-правила, неуместные в тестах). `Domain` не ссылается ни на что, `App` → `Domain` + `QuickResto`. Проверьте, что `dotnet test` находит 0 тестов и завершается успешно. MTP считает «ноль тестов» ошибкой (код 8), поэтому в пустых тестовых проектах он временно игнорируется (`--ignore-exit-code 8`).

### [x] 0.6. CI: сборка и тесты
- **Цель:** каждый push и PR проверяется автоматически.
- **Файлы:** `.github/workflows/ci.yml`.
- **Коммит:** `ci: build and test on push and pull request`
- **Обратить внимание:** `actions/setup-dotnet` с `global-json-file`; кэш NuGet через `actions/cache` (встроенный кэш `setup-dotnet` требует lock-файлов); `dotnet build --no-restore -warnaserror`, `dotnet format --verify-no-changes`, `dotnet test --no-build` (MTP из `global.json`); триггеры — push в `main`, PR, ручной запуск, без изменений только в `*.md`; `permissions: contents: read`, отмена устаревших прогонов. Docker на `ubuntu-latest` уже есть, понадобится для Testcontainers.

---

## Этап 1. Домен: гость

### [x] 1.1. Value object `PhoneNumber`
- **Цель:** единственный способ получить телефон в коде — разобрать и нормализовать в E.164. Ошибка здесь = дубли клиентов в Quick Resto.
- **Файлы:** `Domain/Common/PhoneNumber.cs`, `Domain/CoffeeLoyaltyBot.Domain.csproj`, `Directory.Packages.props` (libphonenumber-csharp), `tests/.../UnitTests/Domain/Common/PhoneNumberTests.cs`, `tests/.../UnitTests/CoffeeLoyaltyBot.UnitTests.csproj` (убран `--ignore-exit-code 8`).
- **Коммит:** `feat(domain): add PhoneNumber value object with E.164 normalization`
- **Обратить внимание:** убрать из `UnitTests.csproj` временный `--ignore-exit-code 8` (ADR-025) — теперь тесты есть. `sealed record` с приватным конструктором и `Parse`/`TryParse` (`readonly record struct` отвергнут: `default` дал бы невалидный номер); `ToString()` возвращает маску; текст `FormatException` без исходного номера. Тесты: `+7 (999) 123-45-67`, `89991234567`, `79991234567`, `9991234567` → `+79991234567`; мусор → ошибка; `Masked()` → `+7******4567`. Регион по умолчанию — `RU`.

### [x] 1.2. Агрегат `Guest` и `Consent`
- **Цель:** гость с жизненным циклом (`AwaitingContact → PendingLink → Active`) и согласиями. Инварианты — в методах сущности.
- **Файлы:** `Domain/Guests/Guest.cs`, `Domain/Guests/Consent.cs`, `Domain/Guests/GuestStatus.cs`, `Domain/Guests/GuestOrigin.cs`, `Domain/Guests/ConsentType.cs`, `tests/.../UnitTests/Domain/Guests/GuestTests.cs`.
- **Коммит:** `feat(domain): add Guest aggregate with consents`
- **Обратить внимание:** `private set`, приватный конструктор для EF, фабрика `Guest.StartRegistration(telegramUserId, firstName, pdConsentVersion, now)`; переходы `SubmitContact(phone)` и `LinkToCustomer(customerId, origin)` (время им не нужно), согласия и блокировка получают `now` параметром. Повтор того же действия — no-op. Поля — только для регистрации (баланс, история, контрольная группа — в 9.1, 9.6, 11.3). `CanReceiveMarketing()` — вычисляемое, не хранится. Недопустимый переход (например, `LinkToCustomer` у `AwaitingContact`) → `InvalidOperationException`. Сущности `Order`/`Offer` пока **не** создаём: появятся вместе с фичами (YAGNI).

---

## Этап 2. База данных

### [x] 2.1. Локальный PostgreSQL
- **Цель:** база для разработки одной командой.
- **Файлы:** `docker-compose.yml`, `.env.example`, `README.md` (раздел запуска).
- **Коммит:** `chore: add local PostgreSQL via docker compose`
- **Обратить внимание:** `postgres:17-alpine` (одна версия везде), именованный volume для данных, healthcheck `pg_isready`, порт только на `127.0.0.1`. Пароль — из `.env` (`${POSTGRES_PASSWORD:?...}` падает с подсказкой, если не задан), не хардкодом в compose. `.env` читает только compose, приложение — нет.

### [x] 2.2. `AppDbContext`
- **Цель:** подключить EF Core + Npgsql, snake_case, строку подключения из конфигурации.
- **Файлы:** `App/Data/AppDbContext.cs`, `App/Data/DataServiceCollectionExtensions.cs` (`AddDatabase`), `App/Program.cs`, `App/CoffeeLoyaltyBot.App.csproj` (пакеты, `UserSecretsId`), `Directory.Packages.props` (Npgsql.EntityFrameworkCore.PostgreSQL 10.0.4, EFCore.NamingConventions 10.0.1, Microsoft.EntityFrameworkCore.Design 10.0.15 — EF Core 11 требует .NET 11), `dotnet-tools.json` в корне (dotnet-ef 10.0.15; в .NET 10 манифест по умолчанию создаётся в корне, а не в `.config/`), `README.md`.
- **Коммит:** `feat(data): add AppDbContext with PostgreSQL`
- **Обратить внимание:** `ApplyConfigurationsFromAssembly` — конфигурации подхватываются сами. `dotnet-ef` как локальный tool (`dotnet tool restore`), чтобы версия совпадала у всех. Строка подключения локально — через `dotnet user-secrets` (`dotnet user-secrets init` в App, ключ `ConnectionStrings:Postgres`, значения — из своего `.env`); `.env` приложение не читает.

### [x] 2.3. Маппинг `Guest` и первая миграция
- **Цель:** таблицы `guests` и `consents`.
- **Файлы:** `App/Data/Configurations/GuestConfiguration.cs`, `App/Data/Configurations/ConsentConfiguration.cs`, `App/Data/Configurations/EnumMaxLength.cs`, `App/Data/AppDbContext.cs` (`DbSet<Guest>`), `App/Data/Migrations/*_InitialGuests.cs` (+ Designer, snapshot), `.editorconfig` (миграции — `generated_code`), `docs/ARCHITECTURE.md` (5.1), `docs/CONVENTIONS.md` (5).
- **Коммит:** `feat(data): map Guest and Consent, add initial migration`
- **Обратить внимание:** `Id` гостя и согласия генерирует приложение (`Guid.CreateVersion7`) → `ValueGeneratedNever()`; `Phone`, `Origin`, `QuickRestoCustomerId` — nullable; `FirstName` — `HasMaxLength(Guest.FirstNameMaxLength)`. Уникальные индексы на `telegram_user_id` и `quick_resto_customer_id` (второй — частичный, `WHERE ... IS NOT NULL`). `PhoneNumber` → `HasConversion` в строку. Enum → строки как в C#. Коллекция согласий через backing field; теневой FK `guest_id` по умолчанию nullable — нужен `IsRequired()`. Сгенерированный код миграции нарушает стиль проекта, поэтому папка помечена `generated_code = true`. **Прочитайте сгенерированную миграцию** перед коммитом: это SQL, который поедет в прод.

### [x] 2.4. Миграции при старте и health check БД
- **Цель:** приложение само приводит схему к актуальной; `/health/ready` проверяет БД.
- **Файлы:** `App/Infrastructure/DatabaseMigrator.cs` (`IHostedService`), `App/Infrastructure/HealthCheckTags.cs`, `App/Program.cs`, `App/CoffeeLoyaltyBot.App.csproj`, `Directory.Packages.props` (Microsoft.Extensions.Diagnostics.HealthChecks.EntityFrameworkCore 10.0.15 — `AddDbContextCheck`), `.editorconfig` (CA1848, CA1873 отключены), `docs/CONVENTIONS.md` (6).
- **Коммит:** `feat(data): apply migrations on startup and add database health check`
- **Обратить внимание:** `IHostedService.StartAsync` выполняется до старта остальных фоновых сервисов, если зарегистрирован первым. БД недоступна при старте — одна попытка, хост падает («Hosting failed to start»), перезапуск — restart-политикой контейнера. `/health/live` при упавшей БД — 200, `/health/ready` — 503. Позже (шаг 4.3) миграция будет выполняться после захвата advisory lock.

### [x] 2.5. Интеграционные тесты на PostgreSQL
- **Цель:** инфраструктура тестов с реальной БД; гость сохраняется и читается со всеми полями, уникальные индексы и каскадное удаление работают, приложение стартует и `/health/ready` = 200.
- **Файлы:** `tests/.../IntegrationTests/Infrastructure/PostgresFixture.cs`, `tests/.../IntegrationTests/AssemblyInfo.cs` (assembly fixture, параллельность выключена), `tests/.../IntegrationTests/Data/GuestPersistenceTests.cs`, `tests/.../IntegrationTests/HealthEndpointsTests.cs`, `tests/.../IntegrationTests/CoffeeLoyaltyBot.IntegrationTests.csproj`, `App/Data/DataServiceCollectionExtensions.cs` (`ConfigureDbContext` — общая настройка для приложения и тестов), `Directory.Packages.props` (Testcontainers.PostgreSql 4.17.0, Microsoft.AspNetCore.Mvc.Testing 10.0.15), `README.md`, `docs/CONVENTIONS.md` (7).
- **Коммит:** `test: add integration tests with Testcontainers PostgreSQL`
- **Обратить внимание:** убрать из `IntegrationTests.csproj` временный `--ignore-exit-code 8` (ADR-025). один контейнер на всю сборку тестов (assembly fixture в xUnit v3), миграции применяются один раз, данные чистятся своим `TRUNCATE` по таблицам модели EF. `DbContextOptions`, взятые из DI, привязаны к своему scope — поэтому настройка вынесена в `ConfigureDbContext`. Параллельность отключается `[assembly: Parallelization(Mode = ParallelMode.None)]` (в xUnit 4 `CollectionBehavior.DisableTestParallelization` устарел). Тест на уникальность ловит `DbUpdateException`. Тест старта приложения через `WebApplicationFactory` на контейнерной БД: миграции применились, `/health/ready` = 200 (перенесено из 2.4).

---

## Этап 3. Сквозные вещи

### [x] 3.1. Структурированное логирование
- **Цель:** Serilog в stdout (JSON в Production), request logging, маскирование ПДн.
- **Файлы:** `App/Infrastructure/LoggingExtensions.cs` (`AddSerilogLogging`, `MaskPersonalData`, уровни request logging), `App/Program.cs` (bootstrap-логгер, `try/catch/finally`, код выхода), `App/appsettings.json` (секция `Serilog` вместо `Logging`), `App/appsettings.Development.example.json`, `App/CoffeeLoyaltyBot.App.csproj`, `Directory.Packages.props` (Serilog.AspNetCore 10.0.0 — 11.x притягивает `Microsoft.Extensions.*` 11.0, исправлено отдельным коммитом), `tests/.../UnitTests/Infrastructure/LoggingExtensionsTests.cs`, `README.md`, `docs/ARCHITECTURE.md` (11.1, 11.2).
- **Коммит:** `feat: add structured logging with Serilog`
- **Обратить внимание:** bootstrap logger, чтобы ошибки при старте тоже попадали в лог. Понизить уровень `Microsoft.EntityFrameworkCore.Database.Command` (иначе SQL с параметрами-телефонами в логах) и `System.Net.Http.HttpClient`. `catch ... when (ex is not HostAbortedException)` — так `dotnet ef` останавливает приложение после сборки хоста, это не ошибка. Без `Destructure.ByTransforming<PhoneNumber>` запись `{@Phone}` выводит полный номер (поле `Value`) — проверено тестом. Запуск dll не из её папки — `appsettings.json` не найдётся, уровни не применятся (в контейнере рабочая папка — папка приложения).

### [x] 3.2. Настройки кофейни с валидацией
- **Цель:** паттерн типизированных настроек на первой секции `Cafe` — дальше по образцу.
- **Файлы:** `App/Options/CafeOptions.cs` (пока только `TimeZone`), `App/Options/OptionsServiceCollectionExtensions.cs` (`AddAppOptions`), `App/Program.cs`, `App/appsettings.json`, `tests/.../UnitTests/Options/OptionsServiceCollectionExtensionsTests.cs`, `docs/ARCHITECTURE.md` (10.2, 10.3), `docs/CONVENTIONS.md` (8).
- **Коммит:** `feat: add validated cafe options`
- **Обратить внимание:** `ValidateOnStart` — проверьте, что приложение падает с понятной ошибкой, если убрать `TimeZone`. Валидация таймзоны — `TimeZoneInfo.TryFindSystemTimeZoneById` в `.Validate(...)` рядом с `ValidateDataAnnotations`. В тестах `ValidateOnStart` проверяется через `IStartupValidator` — его вызывает хост перед стартом. Остальные поля `Cafe` (владелец, чат алертов, `LegalBaseUrl`) добавляются с фичами, которым они нужны.

### [x] 3.3. Время кофейни
- **Цель:** `TimeProvider` в DI и `CafeClock`: «сейчас по времени кофейни», «день кофейни», «тихие часы ли сейчас».
- **Файлы:** `App/Infrastructure/CafeClock.cs` (`LocalNow`, `Today`, `ToCafeDate`, `IsQuietHours(start, end)`), `App/Infrastructure/TimeServiceCollectionExtensions.cs` (`AddCafeTime`), `App/Program.cs`, `tests/.../UnitTests/Infrastructure/CafeClockTests.cs`, `tests/.../UnitTests/CoffeeLoyaltyBot.UnitTests.csproj`, `Directory.Packages.props` (Microsoft.Extensions.TimeProvider.Testing 10.11.1), `docs/GLOSSARY.md`.
- **Коммит:** `feat: add cafe clock based on TimeProvider`
- **Обратить внимание:** тихие часы `21:00–09:00` переходят через полночь — классическая ошибка в сравнении. Тесты на 20:59, 21:00, 03:00, 08:59, 09:00. Интервал `[start, end)` через встроенный `TimeOnly.IsBetween` (умеет полночь), `start == end` — тихих часов нет. Границы — параметрами метода: настройки `QuietHoursStart/End` появятся в `LoyaltyOptions` на шаге 11.7.

---

## Этап 4. Каркас бота

### [x] 4.1. Long polling через релей
- **Цель:** бот получает апдейты и логирует их тип (без содержимого).
- **Файлы:** `App/Options/TelegramOptions.cs`, `App/Options/OptionsServiceCollectionExtensions.cs`, `App/Telegram/TelegramPollingService.cs` (свой цикл `getUpdates`), `App/Telegram/TelegramServiceCollectionExtensions.cs` (`AddTelegram`), `App/Infrastructure/Configuration/DotEnv*.cs` (чтение `.env` в Development, ADR-026), `App/Program.cs`, `App/appsettings.json`, `App/CoffeeLoyaltyBot.App.csproj`, `Directory.Packages.props` (Telegram.Bot 22.10.5.1), `.env.example`, тесты (`UnitTests/Telegram/*`, `UnitTests/Infrastructure/Configuration/*`, `UnitTests/CapturingLogger.cs`, `UnitTests/Options/*`, `IntegrationTests/HealthEndpointsTests.cs`, `IntegrationTests/Infrastructure/ServiceCollectionTestExtensions.cs`), `docs/DECISIONS.md` (ADR-026), `README.md`, `docs/ARCHITECTURE.md` (6.1, 10.1, 10.4), `docs/CONVENTIONS.md` (8), `CLAUDE.md`.
- **Коммит:** `feat(telegram): receive updates via long polling`
- **Обратить внимание:** `TelegramBotClient` с `baseUrl` из настроек (локально можно напрямую, если есть доступ). Каждый апдейт — в своём `IServiceScope`. Исключение в обработке одного апдейта не должно останавливать polling. Токен бота — секрет. Таймаут `HttpClient` — тоже `OperationCanceledException`: останавливает цикл только отмена при остановке приложения. Интеграционный тест убирает `TelegramPollingService` через `ConfigureTestServices`, чтобы не ходить в Telegram. Локально токен — в `.env` (`Telegram__BotToken`, ADR-026).

### [x] 4.2. Роутер, `/start` и `/help`
- **Цель:** маршрутизация апдейтов по обработчикам; экраны и тексты отдельно от логики.
- **Файлы:** `App/Telegram/UpdateRouter.cs`, `App/Telegram/Handlers/StartHandler.cs`, `HelpHandler.cs`, `FallbackHandler.cs`, `App/Telegram/Screens/Screen.cs`, `HelpScreen.cs`, `CommonScreens.cs`, `CommandList.cs`, `App/Telegram/TelegramBotClientExtensions.cs` (`SendScreenAsync`, до 4.4), `App/Telegram/TelegramPollingService.cs` (роутер, `SetMyCommands`, сообщение об ошибке), `App/Telegram/TelegramServiceCollectionExtensions.cs` (`AddUpdateHandlers`), тесты (`UnitTests/Telegram/UpdateRouterTests.cs`, `TelegramPollingServiceTests.cs`, `FakeTelegramBotClient.cs`), `docs/ARCHITECTURE.md` (6.1, 6.2), `docs/GLOSSARY.md`.
- **Коммит:** `feat(telegram): route updates and add help screen`
- **Обратить внимание:** роутер — обычный `switch` с pattern matching. Обработчики регистрируются в DI как scoped. Роутер вызывается из `TelegramPollingService.ProcessUpdateAsync` (scope уже создаётся там). Бот отвечает только в личных чатах. Команда разбирается с учётом `/help@BotName` и аргументов `/start payload`. Тест «ядовитый апдейт не останавливает остальные»: отправка падает на одном апдейте, гость получает «Что-то пошло не так», следующий апдейт обрабатывается. `CallbackData` не создан — появится в 6.2 с первой inline-кнопкой.

### [x] 4.3. Защита от второго экземпляра
- **Цель:** при старте взять `pg_try_advisory_lock`; без него не запускать миграции, бота и задачи (ADR-010, ADR-027).
- **Файлы:** `App/Infrastructure/SingleInstanceLock.cs`, `App/Program.cs` (регистрация первым hosted service), `tests/.../IntegrationTests/Infrastructure/SingleInstanceLockTests.cs`, `tests/.../IntegrationTests/Infrastructure/TestApplication.cs` (общая настройка приложения для тестов), `tests/.../IntegrationTests/HealthEndpointsTests.cs`, `docs/DECISIONS.md` (ADR-027), `docs/ARCHITECTURE.md` (раздел о деплое). `DatabaseMigrator` и `TelegramPollingService` менять не понадобилось: порядок задаёт регистрация.
- **Коммит:** `feat: acquire PostgreSQL advisory lock before starting workers`
- **Обратить внимание:** advisory lock живёт, пока живо **соединение**, поэтому держим отдельное `NpgsqlConnection` на всё время работы, а не из пула EF, и с `Pooling=false`: «закрытое» соединение из пула остаётся открытым вместе с lock (тест это ловит). Hosted services стартуют по порядку регистрации и останавливаются в обратном — lock снимается последним. Lock занят → хост не стартует, код выхода 1 (ADR-027). Через `WebApplicationFactory` исключение старта не видно (его ловит `catch` в `Program`), поэтому порядок проверяется тестом на список `IHostedService`.

### [x] 4.4. Отправка сообщений: `TelegramSender`
- **Цель:** единая точка отправки сообщений: общий лимит скорости, 403 → результат `BotBlocked`. 429 повторяет сам клиент Telegram.Bot (`RetryThreshold = 60`, `RetryCount = 3`).
- **Файлы:** `App/Telegram/ITelegramSender.cs`, `SendResult.cs`, `TelegramSender.cs`, `App/Telegram/TelegramServiceCollectionExtensions.cs` (sender-singleton, опции повтора 429), `App/Telegram/Handlers/*` и `TelegramPollingService` (сообщение об ошибке) — переведены на sender, `App/Telegram/TelegramBotClientExtensions.cs` — удалён; тесты `UnitTests/Telegram/TelegramSenderTests.cs`, `UpdateRouterTests.cs`, `TelegramPollingServiceTests.cs`, `docs/ARCHITECTURE.md` (6.4).
- **Коммит:** `feat(telegram): add sender with rate limiting and error handling`
- **Обратить внимание:** `System.Threading.RateLimiting.TokenBucketRateLimiter` (30/с, очередь). Результат отправки — enum (`Sent`, `BotBlocked`), а не исключение: блокировка — ожидаемый исход (ADR-020). Sender не ходит в БД: `MarkBotBlocked` делает вызывающий сервис. Telegram.Bot 22 сам повторяет 429 — свой повтор поверх дал бы до 9 попыток. В тесте ограничителя `TryReplenish()` при `AutoReplenishment = false` всё равно ждёт реальный `ReplenishmentPeriod`, поэтому в тесте период — 1 тик. `answerCallbackQuery` идёт мимо sender (это не сообщение).

---

## Этап 5. Walking skeleton: приложение на сервере

> Цель этапа — как можно раньше проверить весь путь «push → прод» на почти пустом приложении. Ошибки инфраструктуры дешевле ловить сейчас.

### [x] 5.1. Dockerfile
- **Цель:** образ приложения.
- **Файлы:** `Dockerfile`, `.dockerignore` (allow-list), `.env.example` (`Gss Encryption Mode=Disable`), `README.md` (запуск в Docker-образе), `docs/ARCHITECTURE.md` (13).
- **Коммит:** `build: add Dockerfile`
- **Обратить внимание:** multi-stage (`sdk` → `aspnet` chiseled), сначала копируем `*.csproj` и `Directory.*.props` и делаем `restore` — слой кэшируется. Пользователь не root. Проверьте `docker build` и `docker run` локально. **В обычном chiseled-образе нет tzdata** — `Cafe:TimeZone` не пройдёт валидацию и приложение не стартует: взят вариант `-extra` (tzdata + ICU, шаг 3.2). Образ SDK `10.0` сейчас 10.0.404 — `global.json` (10.0.403, `latestFeature`) его принимает; поднимая версию в `global.json`, проверьте, что такой SDK есть в образе. Npgsql в chiseled пишет «Cannot load library libgssapi_krb5.so.2», пока в строке подключения нет `Gss Encryption Mode=Disable`. `HEALTHCHECK` в образе нет — в chiseled нет curl (шаг 5.4).

### [x] 5.2. Релей к Telegram
- **Цель:** конфигурация Caddy для зарубежного VPS и инструкция по его настройке.
- **Файлы:** `deploy/relay/Caddyfile`, `deploy/relay/README.md`, `docs/ARCHITECTURE.md` (13).
- **Коммит:** `chore: add Telegram API relay configuration`
- **Обратить внимание:** IP-allowlist (`remote_ip`), логи выключены, `header_up Host api.telegram.org`. Без allowlist это открытый прокси. Caddy и без `log` пишет ошибки обработки (`http.log.error`) с URL запроса — а в URL токен, поэтому журнал исключён глобально. Пустой `remote_ip` (переменная не задана) не совпадает ни с одним адресом — релей закрыт, а не открыт (проверено). `{$VAR}` подставляется до разбора Caddyfile, поэтому одна переменная может содержать несколько IP через пробел.

### [x] 5.3. Деплой по push в `main`
- **Цель:** тесты → сборка образа → GHCR → webhook Dokploy.
- **Файлы:** `.github/workflows/deploy.yml`, `.github/workflows/ci.yml` (переиспользуемый: `workflow_call` вместо push в `main`), `README.md` (развёртывание), `docs/ARCHITECTURE.md` (13).
- **Коммит:** `ci: publish image and trigger deployment`
- **Обратить внимание:** тег образа = SHA коммита (+ `latest`), чтобы откатываться на конкретную версию. URL webhook — в GitHub Secrets. Деплой только после зелёных тестов (`needs:`). Если включите защиту ветки с обязательной проверкой CI, учтите `paths-ignore: **/*.md` в `ci.yml`: PR только с документацией будет ждать проверку, которая не запустится. Тесты для push в `main` идут внутри `deploy.yml` (джоб `test` → `ci.yml`), отдельного запуска CI на push нет. Без секрета `DOKPLOY_WEBHOOK_URL` webhook пропускается с предупреждением, образ всё равно публикуется. Имя образа metadata-action приводит к нижнему регистру (`ghcr.io/lenar-e/coffeeloyaltybot`). Проверено только `actionlint`: настоящий прогон — после push.

### [x] 5.4. Инструкция по серверу
- **Цель:** воспроизводимая настройка сервера: Dokploy, переменные, 1 реплика, Recreate, бэкапы, автодеплой, откат, чек-лист безопасности.
- **Файлы:** `docs/deployment.md`, `README.md` (ссылка), `docs/ARCHITECTURE.md` (13).
- **Коммит:** `docs: describe server setup and deployment`
- **Обратить внимание:** чек-лист безопасности из раздела 13 `ARCHITECTURE.md`. Серверов пока нет (В-10): финальная проверка этапа вынесена в шаг 5.5. Пакет GHCR публичный (проверено анонимным запросом манифеста), логин в registry не нужен. Порты Docker обходят ufw — закрытость панели и базы обеспечивают настройки Dokploy. Health check Dokploy — команда в контейнере, в chiseled её нечем выполнить: пока без него (12.2). Из шага 5.3: приложение Dokploy типа Docker с образом `ghcr.io/lenar-e/coffeeloyaltybot:latest`; URL webhook Dokploy → секрет репозитория `DOKPLOY_WEBHOOK_URL`; **[Проверить]** что простой `POST` без тела на webhook Dokploy для Docker-приложения запускает деплой и что пакет в GHCR публичный (иначе — логин в registry в Dokploy с токеном `read:packages`). Из шага 5.2: `Telegram__ApiBaseUrl=https://<RELAY_DOMAIN>` в переменных приложения, IP сервера в РФ — в `RELAY_ALLOWED_IPS` релея (`deploy/relay/README.md`). Из шага 5.1: проверка здоровья контейнера по `/health/live` — средствами Dokploy (в chiseled-образе нет curl для `HEALTHCHECK`); в строке подключения на сервере — `Gss Encryption Mode=Disable`.

### [ ] 5.5. Первый деплой по инструкции
- **Цель:** поднять прод по `docs/deployment.md` и `deploy/relay/README.md`, когда появятся серверы и домен (В-10): `/start` боевому боту отвечает через релей.
- **Файлы:** `docs/deployment.md`, `deploy/relay/README.md` (поправить по факту, снять пометки **[Проверить]**), `docs/ARCHITECTURE.md` (13), секрет `DOKPLOY_WEBHOOK_URL` в GitHub.
- **Коммит:** `docs: verify deployment guide on the production server`
- **Обратить внимание:** не блокирует этап 6 — его можно делать параллельно, как только появятся серверы. Проверить: webhook Dokploy на простой `POST` запускает деплой; Swarm-настройки (1 реплика, `stop-first`, restart policy); имя сети и сервиса для проверки `/health/ready`; бэкап в S3 и пробное восстановление; чек-лист безопасности из `docs/deployment.md`.

---

## Этап 6. Регистрация (без Quick Resto)

### [x] 6.1. Юридические страницы
- **Цель:** статические страницы политики, согласий, правил (черновики со структурой документа и фактами из ARCHITECTURE, с пометкой «Черновик»).
- **Файлы:** `App/wwwroot/legal/privacy.html`, `consent-pd.html`, `consent-marketing.html`, `rules.html`, `legal.css`, `App/Program.cs` (`UseRewriter` + `UseStaticFiles`), `tests/.../IntegrationTests/LegalPagesTests.cs`, `docs/deployment.md` (домен приложения), `docs/ARCHITECTURE.md` (13, 14.4).
- **Коммит:** `feat: serve legal documents as static pages`
- **Обратить внимание:** версия документа указывается на странице и совпадает с `Documents:*Version` в настройках — её сохраняем в согласии. Адреса без `.html` — правило `UseRewriter`. Редакция на странице — видимая «Редакция от …» и `<meta name="document-version">` (тест проверяет, что они совпадают). Домен приложения с HTTPS описан в `docs/deployment.md`.

### [ ] 6.2. Шаг 1: согласие на обработку ПДн
- **Цель:** `/start` → экран со ссылками и кнопкой «Согласен» → гость `AwaitingContact` + согласие → запрос контакта.
- **Файлы:** `App/Features/Registration/RegistrationService.cs`, `App/Features/Registration/RegistrationResult.cs`, `App/Telegram/Handlers/StartHandler.cs`, `App/Telegram/Handlers/ConsentHandler.cs`, `App/Telegram/Screens/RegistrationScreens.cs`, `App/Telegram/CallbackData.cs` (первая константа `consent:pd`; `callback_data` ≤ 64 байт), `App/Telegram/UpdateRouter.cs`, `App/Options/DocumentsOptions.cs`.
- **Коммит:** `feat(registration): record personal data consent`
- **Обратить внимание:** из шага 6.1: `Documents:PersonalDataConsentVersion` и `MarketingConsentVersion` должны совпадать с `<meta name="document-version">` страниц `consent-pd` и `consent-marketing` (сейчас `2026-12-07`) — добавить интеграционный тест на это совпадение (`LegalPagesTests`). Ссылки на страницы строятся из `Cafe:LegalBaseUrl`. Повторное нажатие кнопки не создаёт второго гостя (идемпотентность по `TelegramUserId`). Повторный `/start` продолжает с текущего шага. Payload `cafe_<id>` пока только логируем.

### [ ] 6.3. Шаг 2: контакт
- **Цель:** принять контакт, проверить, что он свой, нормализовать телефон → `PendingLink`. Пока без Quick Resto: экран «Почти готово».
- **Файлы:** `App/Features/Registration/RegistrationService.cs`, `App/Features/Registration/RegistrationResult.cs`, `App/Telegram/Handlers/ContactHandler.cs`, `App/Telegram/Screens/RegistrationScreens.cs`, `tests/.../IntegrationTests/Features/RegistrationServiceTests.cs`.
- **Коммит:** `feat(registration): accept own contact and save phone`
- **Обратить внимание:** `contact.UserId == message.From.Id`, иначе `RegistrationResult.ForeignContact`. Контакт без предшествующего согласия → вернуть на шаг 1. `switch` по результату в обработчике.

### [ ] 6.4. Согласие на рекламу (необязательное)
- **Цель:** после регистрации — предложение подписаться; кнопка «Подписаться» сохраняет согласие на рекламу.
- **Файлы:** `App/Features/Registration/MarketingConsentService.cs`, `App/Telegram/Handlers/MarketingConsentHandler.cs`, `App/Telegram/Screens/RegistrationScreens.cs`, `tests/.../UnitTests/Domain/Guests/GuestTests.cs`.
- **Коммит:** `feat(registration): add optional marketing consent`
- **Обратить внимание:** отказ от рекламы не мешает пользоваться ботом. Отзыв согласия — `RevokedAt`, а не удаление записи: это доказательство для 38-ФЗ.

---

## Этап 7. Клиент Quick Resto

### [ ] 7.0. Исследование API на тестовом облаке (спайк)
- **Цель:** закрыть вопросы из раздела 7.3 `ARCHITECTURE.md` **до** написания клиента. Это не код приложения, а знания и фикстуры.
- **Файлы:** `docs/quickresto/api-notes.md`, `docs/quickresto/requests.http`, `docs/quickresto/samples/*.json` (обезличенные ответы), `docs/quickresto/openapi.json`.
- **Коммит:** `docs: record Quick Resto API findings`
- **Обратить внимание:** `.http`-файлы запускаются прямо из Rider/VS. Учётные данные — через переменные окружения файла (`http-client.private.env.json` в `.gitignore`), не в коде. Сохранённые ответы обезличиваем: из них сделаем WireMock-фикстуры. По итогам **обновить** `ARCHITECTURE.md` (снять пометки «Проверить») и при необходимости ADR-013.

### [ ] 7.1. Клиент: поиск клиента по телефону
- **Цель:** первый метод `FindCustomersByPhoneAsync`, typed `HttpClient`, Basic auth, настройки, регистрация в DI.
- **Файлы:** `QuickResto/IQuickRestoClient.cs`, `QuickResto/QuickRestoClient.cs`, `QuickResto/QuickRestoOptions.cs`, `QuickResto/Models/CustomerDto.cs`, `QuickResto/ServiceCollectionExtensions.cs`, `tests/.../IntegrationTests/QuickResto/QuickRestoClientTests.cs`, `tests/.../IntegrationTests/QuickResto/Fixtures/*.json`, `Directory.Packages.props` (WireMock.Net).
- **Коммит:** `feat(quickresto): add API client with customer search`
- **Обратить внимание:** клиент принимает телефон строкой E.164 и сам приводит её к формату хранения Quick Resto: проект `QuickResto` не зависит от `Domain`. `System.Text.Json` с настройками под формат API. WireMock проверяет и запрос (заголовок авторизации, параметры), и разбор ответа.

### [ ] 7.2. Ошибки Quick Resto
- **Цель:** `QuickRestoException` с `Kind`; маппинг HTTP-кодов и ошибок разбора.
- **Файлы:** `QuickResto/QuickRestoException.cs`, `QuickResto/QuickRestoErrorKind.cs`, `QuickResto/QuickRestoClient.cs`, `tests/.../QuickRestoClientTests.cs`.
- **Коммит:** `feat(quickresto): classify API errors`
- **Обратить внимание:** тело ответа об ошибке логируем без ПДн (или не логируем). `401` → `Unauthorized`; нераспознанный JSON → `UnexpectedResponse`, а не `NullReferenceException` где-то дальше.

### [ ] 7.3. Повторы, таймауты, ограничение скорости
- **Цель:** конвейер устойчивости (ADR-011).
- **Файлы:** `QuickResto/ServiceCollectionExtensions.cs`, `QuickResto/QuickRestoOptions.cs`, `tests/.../QuickRestoClientTests.cs`, `Directory.Packages.props` (Microsoft.Extensions.Http.Resilience).
- **Коммит:** `feat(quickresto): add retries, timeouts and rate limiting`
- **Обратить внимание:** `DisableForUnsafeHttpMethods()` — проверьте тестом, что POST `create` не повторяется на 503, а `list` повторяется. Порядок стратегий важен: общий таймаут снаружи, таймаут попытки внутри повторов.

### [ ] 7.4. Создание клиента и чтение баланса
- **Цель:** `CreateCustomerAsync`, `GetBonusBalanceAsync`.
- **Файлы:** `QuickResto/IQuickRestoClient.cs`, `QuickResto/QuickRestoClient.cs`, `QuickResto/Models/*.cs`, `tests/.../QuickRestoClientTests.cs`, `tests/.../Fixtures/*.json`.
- **Коммит:** `feat(quickresto): create customers and read bonus balance`
- **Обратить внимание:** формы запросов — строго по результатам спайка 7.0, а не по догадкам из OpenAPI.

---

## Этап 8. Регистрация + Quick Resto

### [ ] 8.1. Алерты в служебный чат
- **Цель:** `AlertSender`: сообщение в `Cafe:AlertsChatId` с дедупликацией (одинаковый алерт — не чаще раза в час).
- **Файлы:** `App/Infrastructure/Alerts/AlertSender.cs`, `App/Infrastructure/Alerts/AlertKind.cs`, `App/Program.cs`.
- **Коммит:** `feat: send operational alerts to service chat`
- **Обратить внимание:** в алертах нет ПДн — только `GuestId`, id клиентов Quick Resto. Дедупликация в памяти допустима: потеря при рестарте = один лишний алерт.

### [ ] 8.2. Привязка гостя к клиенту Quick Resto
- **Цель:** `PendingLink` → поиск → (один / несколько / ни одного) → `Active`; баланс; ответ гостю.
- **Файлы:** `App/Features/Registration/CustomerLinkService.cs`, `App/Features/Registration/RegistrationService.cs`, `App/Telegram/Screens/RegistrationScreens.cs`, `Domain/Guests/Guest.cs`, `tests/.../IntegrationTests/Features/CustomerLinkServiceTests.cs` (фейковый `IQuickRestoClient`).
- **Коммит:** `feat(registration): link guest to Quick Resto customer`
- **Обратить внимание:** сохраняем `PendingLink` **до** вызова Quick Resto (ADR-008). Несколько клиентов → выбор + алерт. `QuickRestoException.Unavailable` → гость остаётся `PendingLink` с `next_link_attempt_at`, гостю — «Почти готово».

### [ ] 8.3. Фоновое завершение регистраций
- **Цель:** `PendingWorkJob` повторяет привязку с экспоненциальной паузой; «звонок» для мгновенного запуска; алерт после N попыток.
- **Файлы:** `App/Features/PendingWork/PendingWorkJob.cs`, `App/Features/PendingWork/PendingWorkSignal.cs`, `App/Data/Migrations/*_AddGuestLinkAttempts.cs`, `App/Data/Configurations/GuestConfiguration.cs`, `Domain/Guests/Guest.cs`, `App/Program.cs`.
- **Коммит:** `feat(registration): retry pending registrations in background`
- **Обратить внимание:** в `Guest` добавить поля попыток привязки (`LinkAttempts`, `NextLinkAttemptAt`) с методами и тестами. каждая итерация — новый scope; исключение не убивает цикл. После успешной фоновой привязки сообщаем гостю «Готово, у вас N бонусов». `Channel<bool>` с `BoundedChannelFullMode.DropWrite` и ёмкостью 1.

---

## Этап 9. Баланс и синхронизация

### [ ] 9.1. Экран баланса
- **Цель:** главное меню (постоянная клавиатура) и «💰 Баланс»: из БД, дочитывание с таймаутом при устаревании.
- **Файлы:** `App/Features/Balance/BalanceService.cs`, `App/Options/SyncOptions.cs`, `App/Telegram/Handlers/BalanceHandler.cs`, `App/Telegram/Screens/MenuScreen.cs`, `App/Telegram/Screens/BalanceScreen.cs`.
- **Коммит:** `feat(balance): show bonus balance with cache refresh`
- **Обратить внимание:** в `Guest` добавить `BonusBalance` и `BalanceSyncedAt` (метод обновления баланса + тесты) и миграцию через навык `add-migration`. таймаут дочитывания — свой `CancellationTokenSource.CancelAfter`, связанный с токеном апдейта. Не успели — показываем кэш с «обновлено N мин назад». Формат чисел и дат — русская культура.

### [ ] 9.2. Сущности чеков и бонусных операций
- **Цель:** `Order`, `OrderItem`, `BonusOperation` + маппинг + миграция, строго по результатам спайка 7.0.
- **Файлы:** `Domain/Orders/Order.cs`, `Domain/Orders/OrderItem.cs`, `Domain/Bonuses/BonusOperation.cs`, `Domain/Bonuses/BonusOperationKind.cs`, `App/Data/Configurations/*`, `App/Data/Migrations/*_AddOrdersAndBonusOperations.cs`.
- **Коммит:** `feat(domain): add orders and bonus operations`
- **Обратить внимание:** уникальные индексы по внешним id — основа upsert. Индексы `(guest_id, closed_at)` для правила «уснул» и `(guest_id, occurred_at desc)` для истории.

### [ ] 9.3. Клиент: чеки и бонусные операции
- **Цель:** `ListOrdersAsync(since, page)`, `ListBonusOperationsAsync(...)`, пагинация.
- **Файлы:** `QuickResto/IQuickRestoClient.cs`, `QuickResto/QuickRestoClient.cs`, `QuickResto/Models/*`, тесты и фикстуры.
- **Коммит:** `feat(quickresto): list orders and bonus operations`
- **Обратить внимание:** пагинацию отдаём как `IAsyncEnumerable<T>`, чтобы вызывающий код не знал про страницы.

### [ ] 9.4. Синхронизация чеков
- **Цель:** `SyncJob` + `OrderSyncService`: курсор с перекрытием, upsert чеков гостей бота, пересчёт `daily_order_stats`.
- **Файлы:** `App/Features/Sync/SyncJob.cs`, `App/Features/Sync/OrderSyncService.cs`, `App/Data/SyncCursor.cs`, `App/Data/DailyOrderStats.cs`, `App/Data/Configurations/*`, `App/Data/Migrations/*_AddSyncState.cs`, `tests/.../IntegrationTests/Features/OrderSyncServiceTests.cs`.
- **Коммит:** `feat(sync): sync orders by cursor`
- **Обратить внимание:** курсор двигаем только после коммита. Тест: повторная синхронизация того же окна не создаёт дублей и не меняет счётчики. Возвраты — по результатам спайка.

### [ ] 9.5. Синхронизация операций и балансов
- **Цель:** `BonusSyncService`: операции по курсору (или по гостям с новыми чеками) + балансы.
- **Файлы:** `App/Features/Sync/BonusSyncService.cs`, `App/Features/Sync/SyncJob.cs`, `tests/.../IntegrationTests/Features/BonusSyncServiceTests.cs`.
- **Коммит:** `feat(sync): sync bonus operations and balances`
- **Обратить внимание:** если отдельной сущности операций нет — строим из полей чека (вариант из спайка). Ошибка по одному гостю не останавливает синхронизацию остальных.

### [ ] 9.6. Подгрузка истории существующих клиентов
- **Цель:** `PendingWorkJob` подгружает чеки и операции за `BackfillDays` для `Origin = Existing`.
- **Файлы:** `App/Features/PendingWork/HistoryBackfillService.cs`, `App/Features/PendingWork/PendingWorkJob.cs`, `tests/...`.
- **Коммит:** `feat(sync): backfill history for existing customers`
- **Обратить внимание:** в `Guest` добавить `HistoryBackfilledAt` + миграцию. тот же upsert, что в синхронизации, — переиспользуем маппинг из `OrderSyncService`. `HistoryBackfilledAt` ставим только после успешного завершения.

### [ ] 9.7. Экран операций
- **Цель:** «📜 Операции»: последние 10, кнопка «Ещё» (пагинация через `callback_data`), пометка «история подгружается».
- **Файлы:** `App/Features/History/HistoryService.cs`, `App/Telegram/Handlers/HistoryHandler.cs`, `App/Telegram/Screens/HistoryScreen.cs`.
- **Коммит:** `feat(history): show bonus operations with paging`
- **Обратить внимание:** keyset-пагинация (`occurred_at < :last`) вместо `OFFSET`. «Ещё» редактирует сообщение (`EditMessageText`), а не шлёт новое.

---

## Этап 10. Приватность

### [ ] 10.1. Отписка `/stop` и настройки
- **Цель:** экран «⚙️ Настройки» (подписка вкл/выкл, удаление); `/stop` отзывает согласие на рекламу немедленно; `SendResult.BotBlocked` при отправке → `Guest.MarkBotBlocked` (делает вызывающий сервис, sender в БД не ходит — шаг 4.4).
- **Файлы:** `App/Features/Privacy/PrivacyService.cs`, `App/Telegram/Handlers/SettingsHandler.cs`, `App/Telegram/Screens/SettingsScreen.cs`, `Domain/Guests/Guest.cs`.
- **Коммит:** `feat(privacy): add settings screen and unsubscribe`
- **Обратить внимание:** гость снова написал боту → снять `BotBlockedAt`.

### [ ] 10.2. Удаление данных `/delete`
- **Цель:** подтверждение кнопкой → каскадное удаление гостя.
- **Файлы:** `App/Features/Privacy/PrivacyService.cs`, `App/Telegram/Handlers/SettingsHandler.cs`, `App/Telegram/Screens/SettingsScreen.cs`, `tests/.../IntegrationTests/Features/PrivacyServiceTests.cs`.
- **Коммит:** `feat(privacy): delete guest data on request`
- **Обратить внимание:** тест проверяет, что после удаления в БД не осталось строк гостя ни в одной таблице. Снятие скидки в Quick Resto добавим в 11.8, когда появятся предложения.

---

## Этап 11. Возврат гостей

### [ ] 11.1. Правило «уснул»
- **Цель:** `ChurnPolicy` — чистая функция с `ChurnAssessment` (результат + причина).
- **Файлы:** `Domain/Loyalty/ChurnPolicy.cs`, `Domain/Loyalty/ChurnAssessment.cs`, `Domain/Loyalty/ChurnSettings.cs`, `tests/.../UnitTests/Domain/Loyalty/ChurnPolicyTests.cs`.
- **Коммит:** `feat(domain): add churn policy`
- **Обратить внимание:** самый важный по тестам шаг. Границы: ровно `MinVisits`, ровно порог дней, один визит, все визиты в один день, медиана чётного числа интервалов. Визит = день кофейни (Д-4).

### [ ] 11.2. Любимый напиток
- **Цель:** `FavoriteDishPolicy`.
- **Файлы:** `Domain/Loyalty/FavoriteDishPolicy.cs`, `tests/.../UnitTests/Domain/Loyalty/FavoriteDishPolicyTests.cs`.
- **Коммит:** `feat(domain): detect favorite dish`
- **Обратить внимание:** ничья — по последней покупке. Нет позиций — нет предложения (или общее?) — **[Вопрос]** В-9.

### [ ] 11.3. Сущность `Offer` и контрольная группа
- **Цель:** машина состояний предложения (ADR-014), назначение контрольной группы (ADR-024).
- **Файлы:** `Domain/Offers/Offer.cs`, `Domain/Offers/OfferStatus.cs`, `Domain/Loyalty/ControlGroupAssignment.cs`, `App/Data/Configurations/OfferConfiguration.cs`, `App/Data/Migrations/*_AddOffers.cs`, `tests/.../UnitTests/Domain/Offers/OfferTests.cs`.
- **Коммит:** `feat(domain): add offer lifecycle and control group`
- **Обратить внимание:** в `Guest` добавить `IsInControlGroup` (назначается при регистрации) + миграцию. тесты на все допустимые и недопустимые переходы. Хэш для контрольной группы — стабильный (не `GetHashCode()`, он меняется между запусками).

### [ ] 11.4. Каркас ежедневных задач
- **Цель:** базовый класс `DailyJob`: проверка раз в минуту, время кофейни, `job_runs`.
- **Файлы:** `App/Infrastructure/Scheduling/DailyJob.cs`, `App/Data/JobRun.cs`, `App/Data/Configurations/JobRunConfiguration.cs`, `App/Data/Migrations/*_AddJobRuns.cs`, `tests/.../UnitTests/Infrastructure/DailyJobScheduleTests.cs`.
- **Коммит:** `feat(jobs): add daily schedule with run tracking`
- **Обратить внимание:** логику «пора ли запускать» выносим в чистый метод — тестируется с `FakeTimeProvider` без ожидания. Запуск пропущен (сервер лежал) → запустить при подъёме.

### [ ] 11.5. Клиент: группа клиентов
- **Цель:** `AddCustomerToGroupAsync`, `RemoveCustomerFromGroupAsync`, `ListGroupMembersAsync`.
- **Файлы:** `QuickResto/IQuickRestoClient.cs`, `QuickResto/QuickRestoClient.cs`, `QuickResto/Models/*`, тесты и фикстуры.
- **Коммит:** `feat(quickresto): manage customer group membership`
- **Обратить внимание:** операции должны быть идемпотентны: добавить уже добавленного — не ошибка. Если API этого не гарантирует — обеспечить в клиенте.

### [ ] 11.6. Выдача предложений
- **Цель:** `WinBackJob` + `OfferIssuer`: уснувшие → `Offer` (`Control` или `Created`) → скидка в Quick Resto → `DiscountActive`.
- **Файлы:** `App/Features/WinBack/WinBackJob.cs`, `App/Features/WinBack/OfferIssuer.cs`, `App/Options/LoyaltyOptions.cs`, `tests/.../IntegrationTests/Features/OfferIssuerTests.cs`.
- **Коммит:** `feat(winback): issue return offers`
- **Обратить внимание:** выборка кандидатов одним запросом с визитами за 60 дней, а не N+1. Cooldown учитывает и контрольные предложения.

### [ ] 11.7. Отправка предложений
- **Цель:** `DiscountActive` → сообщение (вне тихих часов, с лимитом скорости) → `Sent`; кнопка «Не присылать предложения».
- **Файлы:** `App/Features/WinBack/OfferSender.cs`, `App/Features/WinBack/WinBackJob.cs`, `App/Telegram/Screens/OfferScreen.cs`, `App/Options/LoyaltyOptions.cs` (`QuietHoursStart`/`QuietHoursEnd`, формат `HH:mm`), `tests/...`.
- **Коммит:** `feat(winback): send offer messages respecting quiet hours`
- **Обратить внимание:** `BotBlocked` → `Cancelled` + снятие скидки. Порядок «отправить, затем закоммитить `Sent`» = at-least-once (ADR-014). Тихие часы — `CafeClock.IsQuietHours(options.QuietHoursStart, options.QuietHoursEnd)` (шаг 3.3).

### [ ] 11.8. Закрытие предложений и сверка группы
- **Цель:** `OfferCloser`: погашенные/истёкшие/отменённые → убрать из группы → `Closed`; ежедневная сверка состава группы; снятие скидки при `/stop` и `/delete`.
- **Файлы:** `App/Features/WinBack/OfferCloser.cs`, `App/Features/WinBack/DiscountGroupReconciler.cs`, `App/Features/WinBack/WinBackJob.cs`, `App/Features/Privacy/PrivacyService.cs`, `tests/...`.
- **Коммит:** `feat(winback): close offers and reconcile discount group`
- **Обратить внимание:** главная гарантия этапа — никто не остаётся в группе без активного предложения. Неудачное снятие → алерт. «Погашено» определяем по чеку с признаком скидки (по результатам спайка).

### [ ] 11.9. Атрибуция возвращений
- **Цель:** чек в течение `ReturnAttributionDays` после предложения (в том числе контрольного) → `ReturnedAt`, `ReturnOrderId`.
- **Файлы:** `App/Features/WinBack/ReturnAttribution.cs`, `App/Features/WinBack/WinBackJob.cs`, `tests/...`.
- **Коммит:** `feat(winback): attribute returns to offers`
- **Обратить внимание:** одинаковая логика для обеих групп, иначе сравнение нечестное.

---

## Этап 12. Отчёт и мониторинг

### [ ] 12.1. Еженедельный отчёт
- **Цель:** `WeeklyReportJob` + `WeeklyReportBuilder`: метрики из раздела 11.5 `ARCHITECTURE.md`.
- **Файлы:** `App/Features/Reports/WeeklyReportJob.cs`, `App/Features/Reports/WeeklyReportBuilder.cs`, `App/Features/Reports/WeeklyReport.cs`, `App/Options/ReportOptions.cs`, `App/Telegram/Screens/WeeklyReportScreen.cs`, `tests/...`.
- **Коммит:** `feat(reports): send weekly report to owner`
- **Обратить внимание:** расчёт метрик (чистый) отдельно от форматирования (экран) — так тестируется без Telegram. Недельные границы — по времени кофейни.

### [ ] 12.2. Health checks синхронизации
- **Цель:** `/health/ready` учитывает свежесть синхронизации и advisory lock.
- **Файлы:** `App/Infrastructure/Health/SyncFreshnessHealthCheck.cs`, `App/Infrastructure/Health/SingleInstanceLockHealthCheck.cs` (соединение `SingleInstanceLock` живо — при обрыве PostgreSQL молча снимает lock), `App/Infrastructure/SingleInstanceLock.cs`, `App/Program.cs`.
- **Коммит:** `feat: report sync freshness in readiness check`
- **Обратить внимание:** liveness не должен зависеть от внешних систем, иначе оркестратор будет перезапускать здоровый процесс при сбое Quick Resto. Из шага 5.4: решить, нужна ли автоматическая проверка контейнера (health check Dokploy — команда внутри контейнера, в chiseled нет curl: например, режим `--healthcheck` в самом приложении) или внешний мониторинг `/health/ready`.

### [ ] 12.3. Мониторинг и очистка
- **Цель:** `HealthMonitorJob` (алерты: синхронизация застряла, задача не выполнилась, зависшие `PendingLink`) и `CleanupJob` (брошенные регистрации, ночное обновление балансов).
- **Файлы:** `App/Features/Monitoring/HealthMonitorJob.cs`, `App/Features/Monitoring/CleanupJob.cs`, `App/Program.cs`, `tests/...`.
- **Коммит:** `feat: add health monitor and cleanup jobs`
- **Обратить внимание:** алерт «задача не выполнилась» сверяет `job_runs` с ожидаемым расписанием.

---

## Этап 13. Подготовка к запуску

### [ ] 13.1. Трекер ошибок
- **Цель:** Sentry SDK → GlitchTip (или Sentry SaaS) без ПДн (ADR-022).
- **Файлы:** `App/Program.cs`, `App/Infrastructure/ErrorTracking/PiiScrubber.cs`, `App/appsettings.json`, `.env.example`, `Directory.Packages.props` (Sentry.AspNetCore, Sentry.Serilog), `docs/deployment.md`.
- **Коммит:** `feat: report errors to tracker without personal data`
- **Обратить внимание:** `SendDefaultPii = false`, `BeforeSend` вычищает телефоны регуляркой. Пустой DSN = трекер выключен (локально).

### [ ] 13.2. Финальные юридические тексты и версии
- **Цель:** заменить черновики текстами от юриста, обновить версии документов.
- **Файлы:** `App/wwwroot/legal/*.html`, `App/appsettings.json` (`Documents`).
- **Коммит:** `docs: publish final legal documents`
- **Обратить внимание:** смена версии не требует повторного согласия от уже зарегистрированных, если юрист не скажет иначе. Из шага 6.1: убрать баннер «Черновик» и `<meta name="robots" content="noindex">`, заполнить все `[…]`, обновить редакцию в `<meta name="document-version">`, в «Редакция от …» и в `Documents:*Version` (тест сверяет их).

### [ ] 13.3. Чек-лист запуска
- **Цель:** ручной сквозной сценарий на тестовом облаке + проверка бэкапа и восстановления + проверка алертов.
- **Файлы:** `docs/manual-test.md`, `docs/launch-checklist.md`.
- **Коммит:** `docs: add manual test plan and launch checklist`
- **Обратить внимание:** восстановление из бэкапа реально выполнить на отдельной базе, а не «бэкапы же есть».

---

## Открытые вопросы к владельцу продукта

Ответы нужны до указанного шага; до тех пор действует допущение.

| # | Вопрос | Нужен до | Допущение сейчас |
|---|--------|----------|------------------|
| В-1 | В задаче упомянуты **уровни** лояльности. Они нужны? Если да — они настроены в Quick Resto или их придумываем мы? | этап 9 | уровней нет (Д-2) |
| В-2 | Бот должен **сам начислять или списывать** бонусы (например, приветственный бонус) или только показывать? | этап 8 | только показывает (Д-1) |
| В-3 | Нужен ли **приветственный бонус** за регистрацию и какой? | этап 8 | нет |
| В-4 | Когда будет **доступ к тестовому облаку Quick Resto**? От него зависит этап 7 и всё после | шаг 7.0 | — |
| В-5 | Трекер ошибок: **self-hosted GlitchTip** (ПДн не покидают РФ, +1 контейнер) или **Sentry SaaS** со скраббингом? | шаг 13.1 | GlitchTip |
| В-6 | Если скидку группы нельзя ограничить одним напитком — **какой процент на весь чек** допустим? | шаг 11.6 | 30% на 7 дней |
| В-7 | После `/delete` можно ли хранить **обезличенный** результат предложения для статистики? (вопрос к юристу) | шаг 10.2 | удаляем всё |
| ~~В-8~~ | ~~Язык сообщений коммитов~~ — **отвечено 2026-11-28: английский** | шаг 0.1 | — |
| В-9 | Что предлагать уснувшему гостю, **у которого нет явного любимого напитка**? | шаг 11.2 | скидка на любой напиток |
| ~~В-10~~ | ~~Есть ли уже серверы и домен~~ — **отвечено 2026-12-07: пока нет**; инструкции готовы (5.2, 5.4), первый деплой — шаг 5.5, когда появятся | этап 5 | — |
| В-11 | Кто получает **алерты** (служебный чат) и кто объединяет дубли клиентов в Quick Resto? | шаг 8.1 | владелец |
| ~~В-12~~ | ~~Горизонт второй кофейни~~ — **отвечено 2026-12-05: нет, одна кофейня** (Д-3 подтверждено) | этап 2 | — |
