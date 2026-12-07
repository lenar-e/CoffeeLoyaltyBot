# Прогресс разработки

Рабочий журнал, по которому навык `/next-step` продолжает работу в любом новом чате. Обновляется на каждом этапе шага и коммитится вместе с ним.

Статусы шага: `not-started` → `discussing` (план и вопросы) → `implementing` → `awaiting-commit` → `done`.

## Текущий шаг

- **Шаг:** 6.2 — Шаг 1: согласие на обработку ПДн
- **Статус:** not-started

## Решения по текущему шагу

_Пока нет._

## Допущения по текущему шагу

_Пока нет._

## Что осталось по текущему шагу

_Пока нет._

## Заметки на будущее

Идеи и находки, которые относятся к следующим шагам и не реализуются сейчас (YAGNI).

- Шаг 5.5 «Первый деплой по инструкции» ждёт серверов и домена (В-10, ответ 2026-12-07: пока нет). Он не блокирует этап 6: когда серверы появятся, запустите `/next-step 5.5`.
- К первому релизу для гостей (после этапа 9): добавить в ROADMAP шаг с `CHANGELOG.md` в формате Keep a Changelog — «что нового в версии» для владельца и для откатов; собирать из сообщений Conventional Commits.

## Журнал

Лог всех шагов и принятых по ним решений. Новые записи сверху. Когда шаг закрыт, все его решения и допущения переносятся сюда из разделов выше, значимые — ещё и в ADR. Формат:

```markdown
- **дата · шаг · `сообщение коммита`**
  - Решения: ...
  - Допущения: ...
  - ADR: ...
  - Заметки: ...
```

- **2026-12-07 · 6.1 · `feat: serve legal documents as static pages`**
  - Решения: адреса без `.html` (`/legal/privacy`, `consent-pd`, `consent-marketing`, `rules`) — `UseRewriter` (`^legal/([a-z-]+)$` → `.html`) перед `UseStaticFiles`, прочие и заглавные буквы → 404; черновики — структура типового документа с фактами из ARCHITECTURE (состав данных, цели, сроки, `/stop`, `/delete`, контрольная группа, промежуточный сервер за рубежом), реквизиты и неясное — `[…]`, баннер «Черновик» и `noindex`; редакция — дата `2026-12-07` дважды: видимая «Редакция от» и `<meta name="document-version">`, тест сверяет их; общий `legal.css` без внешних шрифтов и скриптов, светлая и тёмная тема; домен приложения с HTTPS в Dokploy (порт 8080, без Ports), `/health/*` тоже доступен снаружи.
  - Допущения: [Допущение] сверка редакции страницы с `Documents:*Version` — в 6.2 вместе с `DocumentsOptions`.
  - ADR: —
  - Заметки: страницы проверены из Docker-образа (`wwwroot` публикуется): 200 `text/html`, CSS `text/css`, неизвестный документ 404.

- **2026-12-07 · 5.4 · `docs: describe server setup and deployment`**
  - Решения: В-10 отвечен — серверов и домена пока нет, пишем инструкцию с пометками [Проверить], первый деплой и финальная проверка этапа — новый шаг 5.5 (не блокирует этап 6); приложение наружу не открываем до 6.1 (`/legal`), `/health/ready` проверяем с сервера временным контейнером `curlimages/curl` в сети Dokploy; Docker-healthcheck в Dokploy не настраиваем (команда внутри контейнера, в chiseled нет curl/shell) — падение = код 1 + restart policy, вернуться в 12.2; PostgreSQL 17 как сервис Dokploy без External Port, бэкапы в S3 в РФ ежедневно, 30 дней, ежемесячная проверка восстановления во временную базу; приложение — Docker-провайдер, `ghcr.io/lenar-e/coffeeloyaltybot:latest` без логина, 1 реплика, `stop-first`, без Domains/Ports, `ASPNETCORE_ENVIRONMENT` не задаём; отдельный боевой бот; панель Dokploy — HTTPS-домен, закрыт `IP:3000`, 2FA, без IP-allowlist (через неё идёт webhook из GitHub Actions); откат — тег `sha-<хэш>` и возврат `latest` после исправления.
  - Допущения: —
  - ADR: —
  - Заметки: первый прогон `Deploy` (80cb0a5) — `test`, `publish`, `deploy` зелёные; анонимный запрос манифестов `latest` и `sha-80cb0a5` в GHCR → 200, пакет публичный; порты Docker обходят ufw — закрытость панели и базы задают настройки Dokploy.

- **2026-12-07 · 5.3 · `ci: publish image and trigger deployment`**
  - Решения: `ci.yml` переиспользуемый (`pull_request`, `workflow_call`, `workflow_dispatch`), push в `main` обслуживает `deploy.yml`: `test` (uses: ci.yml) → `publish` → `deploy`, тесты идут один раз; push только с `*.md` не деплоится, ручной запуск — `workflow_dispatch`; `publish` только на `main` (ручной запуск на другой ветке — только тесты); образ `ghcr.io/<owner>/<repo>` (metadata-action приводит к нижнему регистру) с тегами `sha-<короткий хэш>` и `latest`, `linux/amd64`, кэш слоёв `type=gha`; вход в GHCR по `GITHUB_TOKEN`, `packages: write` только у `publish`; webhook — `POST` на секрет `DOKPLOY_WEBHOOK_URL`, без секрета — warning и пропуск; `concurrency: deploy` без отмены начатого деплоя; версии actions — актуальные мажорные (build-push v7, login v4, metadata v6, setup-buildx v4), checkout@v5 как в `ci.yml`.
  - Допущения: —
  - ADR: —
  - Заметки: репозиторий публичный — пакет GHCR, вероятно, тоже публичный, Dokploy скачает без логина; **[Проверить]** в 5.4 поведение webhook Dokploy для Docker-приложения на простой `POST` и видимость пакета; workflow проверен только `actionlint` — настоящий прогон после push.

- **2026-12-06 · 5.2 · `chore: add Telegram API relay configuration`**
  - Решения: HTTPS на поддомене с автоматическим сертификатом Let's Encrypt, код приложения не меняется; Caddy из официального apt-репозитория (systemd), Caddyfile в `/etc/caddy`; домен и разрешённые IP — переменные `RELAY_DOMAIN`, `RELAY_ALLOWED_IPS` в systemd override, не в git; пропускаем только `remote_ip` из списка и пути `/bot*` (файлы `/file/bot*` не нужны), остальное — `abort`; журнал доступа не включён, `http.log.error` (URL с токеном) исключён глобально; `header_up Host api.telegram.org`, `X-Forwarded-For/Host/Proto` удаляются; firewall — 22, 80 (ACME HTTP-01), 443; проверка с сервера через `read -s TOKEN`, чтобы токен не попал в историю; приложение подключается `Telegram__ApiBaseUrl`.
  - Допущения: [Допущение] В-10: серверов и домена пока нет — конфигурация и инструкция применяются, когда появится VPS.
  - ADR: —
  - Заметки: проверено в Docker (`caddy:2` v2.11.9): без `RELAY_DOMAIN` конфиг не загружается, без `RELAY_ALLOWED_IPS` — все запросы `abort` (fail-closed); с разрешённым IP `getMe` через релей → `ok:true`, `/` и `/file/bot…` → пустой ответ, чужой IP → пустой ответ; эхо-upstream подтвердил `Host: api.telegram.org` и отсутствие `X-Forwarded-For`; токена в логах Caddy нет; IPv6 сервера в РФ нужно добавить в allowlist, если он выходит по IPv6.

- **2026-12-06 · 5.1 · `build: add Dockerfile`**
  - Решения: multi-stage `sdk:10.0` → `aspnet:10.0-noble-chiseled-extra` (tzdata для `Cafe:TimeZone`, ICU для русской культуры); слой restore кэшируется: сначала `*.csproj`, `global.json`, `Directory.*.props`, `.editorconfig` (стиль — часть сборки); `publish -c Release --no-restore -p:UseAppHost=false`, тесты в образе не запускаем (их запускает CI); пользователь `app` (UID 1654) явно через `USER $APP_UID`, `EXPOSE 8080`; `.dockerignore` — allow-list (`src/` и файлы сборки, без `bin/obj`); `HEALTHCHECK` нет — в chiseled нет curl, проверка `/health/live` в Dokploy (5.4); локальный запуск — `docker run --env-file .env` с `Host=host.docker.internal`, команды в README, `docker-compose.yml` не меняли; «Cannot load library libgssapi_krb5.so.2» от Npgsql убираем через `Gss Encryption Mode=Disable` в строке подключения (`.env.example`, README, сервер — 5.4), код не меняли.
  - Допущения: —
  - ADR: —
  - Заметки: образ SDK `10.0` = 10.0.404, `global.json` (10.0.403, `latestFeature`) его принимает; проверено вручную: `/health/live` и `/health/ready` = 200 в Production, второй контейнер завершается с кодом 1 (lock), `docker stop` — штатная остановка с кодом 0 и снятием lock.

- **2026-12-06 · 4.4 · `feat(telegram): add sender with rate limiting and error handling`**
  - Решения: `ITelegramSender.SendAsync(chatId, Screen, ct)` → `SendResult` (`Sent`, `BotBlocked`); `TelegramSender` — singleton, общий `TokenBucketRateLimiter` 30/с с очередью 1000 (переполнение → `InvalidOperationException`), лимита на чат нет; любой 403 → `BotBlocked` без разбора текста, Information-лог без chat id; sender в БД не ходит — `MarkBotBlocked` делает вызывающий сервис (шаг 10.1 поправлен); 429 повторяет встроенный механизм Telegram.Bot (`RetryThreshold = 60`, `RetryCount = 3`, заданы явно в `AddTelegram`), своего повтора нет, 429 до sender — исключение; остальные ошибки — исключения; `answerCallbackQuery` остаётся вызовом `ITelegramBotClient`; ограничитель передаётся в конструктор (`TelegramSender.CreateRateLimiter()`), sender владеет им и освобождает; `SendScreenAsync` удалён.
  - Допущения: —
  - ADR: —
  - Заметки: встроенный повтор 429 ждёт по реальным часам, модульным тестом не проверяется; в .NET 10 `TokenBucketRateLimiter.TryReplenish()` при `AutoReplenishment = false` не добавляет токены, пока не прошёл реальный `ReplenishmentPeriod` — в тестах период 1 тик.

- **2026-12-06 · 4.3 · `feat: acquire PostgreSQL advisory lock before starting workers`**
  - Решения: lock занят → `StartAsync` бросает `InvalidOperationException`, хост не стартует (Fatal, код выхода 1), а не «работает с ready = 503» — hosted services стартуют до HTTP-сервера; `SingleInstanceLock` — первый hosted service (`IHostedService`, `IAsyncDisposable`), миграции и polling не меняли — порядок задаёт регистрация; своё `NpgsqlConnection` с `Pooling=false` и `ApplicationName` для `pg_stat_activity`, держится всё время работы, `StopAsync` закрывает его; ключ — константа `LockKey = 0x436F_6666_6565` («Coffee»); обрыв соединения сейчас не отслеживаем — health check lock в 12.2; настройка тестового приложения вынесена в `TestApplication.Create`.
  - Допущения: —
  - ADR: ADR-027 (вторая копия падает при старте), ADR-010 помечен «уточнено».
  - Заметки: 138 тестов (+3 интеграционных); `Pooling=true` и регистрация lock после мигратора ловятся тестами; исключение старта через `WebApplicationFactory` не видно (`catch` в `Program` + `ObjectDisposedException` у фабрики) — проверяем порядок `IHostedService`; вручную: lock из `psql` → «Another copy of the application is already running», код 1, без миграций и polling; в ходе ручной проверки один запуск со старой сборкой минуту работал с тестовым ботом (polling).
- **2026-12-06 · 4.2 · `feat(telegram): route updates and add help screen`**
  - Решения: `UpdateRouter` — `switch` с pattern matching, вызывается из `ProcessUpdateAsync` в scope апдейта; роутер и обработчики scoped (`AddUpdateHandlers`); только личные чаты, группы и каналы пропускаются (Debug-лог); команда — без регистра, `@BotName` и аргументов (`ParseCommand`); `/start` пока = приветствие + справка без меню (в 6.2 станет регистрацией); неизвестное сообщение — подсказка, неизвестный callback — `AnswerCallbackQuery` (`FallbackHandler`); `CallbackData` не создаём до 6.2 (YAGNI); экран — `Screen(Text, Markup)`, HTML; отправка до 4.4 — расширение `SendScreenAsync`; при сбое обработки гостю «Что-то пошло не так» из `CommonScreens`, сбой и этой отправки — Warning; `SetMyCommands` (`/start`, `/help` из `CommandList`) при старте polling, сбой — Warning; текст справки строит список команд из `CommandList`.
  - Допущения: [Допущение] текст `/help` — черновик без цифр и ссылок; ссылки — в 6.1, финальный текст — в 13.2.
  - ADR: —
  - Заметки: 135 тестов (+18 unit); порча фильтра личных чатов и отправки сообщения об ошибке ловится 5 тестами; строгие анализаторы (IDE0005, IDE0051) ломают сборку на «закомментированной» порче — порчу нужно делать компилируемой; вручную в Telegram не проверялось.
- **2026-12-05 · 4.1 · `feat(telegram): receive updates via long polling`**
  - Решения: свой цикл `getUpdates` вместо `ReceiveAsync` — `offset` сдвигается после обработки (at-least-once), запрашиваем только `message` и `callback_query`, накопленные за деплой апдейты обрабатываем; пауза при сбое запроса 5 с, удваивается до 1 мин, сбрасывается после успеха; каждый апдейт — в своём DI-scope и log scope `UpdateId`, в лог только тип и id; исключение обработки апдейта логируется, цикл продолжается, остановить его может только отмена при остановке (таймаут `HttpClient` — не отмена); `TelegramOptions`: `[Required]` `BotToken` с проверкой формата (сообщение без значения), необязательный `[Url] ApiBaseUrl`; `TelegramBotClient` — singleton, `SocketsHttpHandler.PooledConnectionLifetime` 5 мин, логирование HTTP этого клиента выключено (токен в URL); Telegram.Bot 22.10.5.1 (MIT, зависимости ниже .NET 10); в интеграционном тесте — фиктивный токен и удаление `TelegramPollingService` через `ConfigureTestServices`, флага `Telegram:Enabled` нет; приложение в Development читает `.env` из корня репозитория (свой провайдер, перед переменными окружения, пустые значения пропускаются, в Production не читается).
  - Допущения: [Допущение] пауза при сбое `getUpdates` — 5 с с удвоением до 1 мин.
  - ADR: ADR-026 (локальная конфигурация из `.env` в Development), ADR-021 помечен «дополнено».
  - Заметки: 112 тестов (+47 вместе с переделанными тестами настроек); порча паузы и `offset` ловится тестами, 5 прогонов подряд стабильны; вручную: тестовый бот, токен из `.env`, сообщение с именем и телефоном → «Received update N of type Message», ни текста, ни токена в логе; токен через `user-secrets set` трижды попадал не в то хранилище — причина перехода на `.env`; тест «ядовитого» апдейта перенесён в 4.2.
- **2026-12-05 · 3.3 · `feat: add cafe clock based on TimeProvider`**
  - Решения: `TimeProvider.System` и `CafeClock` — singleton через `AddCafeTime` (`Infrastructure/TimeServiceCollectionExtensions.cs`); `CafeClock` — primary constructor (`TimeProvider`, `IOptions<CafeOptions>`), пояс находится один раз; API: `LocalNow` (`DateTimeOffset` со смещением кофейни), `Today`, `ToCafeDate(DateTimeOffset)`, `IsQuietHours(TimeOnly start, TimeOnly end)`; границы тихих часов — параметрами, настройки — в `LoyaltyOptions` на шаге 11.7; интервал `[start, end)` через `TimeOnly.IsBetween`, `start == end` — тихих часов нет; Microsoft.Extensions.TimeProvider.Testing 10.11.1 только в UnitTests.
  - Допущения: —
  - ADR: —
  - Заметки: 21 новый тест (86 всего); наивное сравнение `start <= t && t < end` и дата по UTC ловятся тестами (9 падений при порче); транзитивных пакетов 11.x нет.
- **2026-12-05 · 3.2 · `feat: add validated cafe options`**
  - Решения: `CafeOptions` — `sealed`, `SectionName = "Cafe"`, пока только `[Required] TimeZone` (остальные поля — с фичами); пояс пилотной кофейни — `Europe/Moscow` (IANA); проверка пояса — `.Validate(TryFindSystemTimeZoneById, "Cafe:TimeZone must be a known IANA time zone id...")`, пустое значение сообщает только `[Required]`; регистрация всех секций — `AddAppOptions` в `Options/OptionsServiceCollectionExtensions.cs`; `ValidateOnStart`.
  - Допущения: —
  - ADR: —
  - Заметки: 4 unit-теста (65 всего), `ValidateOnStart` проверяется через `IStartupValidator`; вручную: пустой и ошибочный пояс — код выхода 1 и понятное сообщение (дважды: хост + наш `Fatal`); в ROADMAP 5.1 — chiseled-образ без tzdata не пройдёт валидацию, нужен `-extra`.
- **2026-12-05 · исправление 3.1 · `fix(deps): use Serilog.AspNetCore 10.x matching .NET 10`**
  - Решения: Serilog.AspNetCore 11.0.1 → 10.0.0: 11.x поддерживает net10.0, но притягивает `Microsoft.Extensions.*` 11.0.0 (DI, Options, Logging, Configuration) поверх библиотек .NET 10; правило «пакеты под версию .NET — той же мажорной версии» добавлено в CONVENTIONS 11, проверка транзитивных версий — в навык `check`.
  - Допущения: —
  - ADR: —
  - Заметки: найдено на шаге 3.2 — тест увидел API `IAsyncStartupValidator` из `Microsoft.Extensions.Options` 11; после исправления транзитивных 11.x нет, 61 тест зелёный; работа по шагу 3.2 на время исправления — в `git stash` («step 3.2 in progress»).
- **2026-12-05 · 3.1 · `feat: add structured logging with Serilog`**
  - Решения: Serilog.AspNetCore 11.0.1 (поддерживает net10.0); уровни — секция `Serilog` в appsettings (`ReadFrom.Configuration`), вывод и формат — в коде по окружению; Production — `RenderedCompactJsonFormatter`, иначе текст; EF Command и HttpClient — `Warning`; настройка в `Infrastructure/LoggingExtensions.cs` (`AddSerilogLogging`, `MaskPersonalData`, `UseSerilogRequestLoggingWithLevels`); request logging: успешные `/health/*` — Debug, `/health/*` с 5xx — Warning, исключение или 5xx — Error, остальное — Information; `PhoneNumber` маскируется при деструктуризации; bootstrap-логгер, `Log.Fatal` и код выхода 1 при сбое старта, `HostAbortedException` не считается сбоем; секция `Logging` удалена; `appsettings.Development.example.json` — `CoffeeLoyaltyBot` Debug и SQL EF Information.
  - Допущения: —
  - ADR: —
  - Заметки: 8 новых unit-тестов (61 всего), порча маскирования ловится тестом; вручную проверены JSON в Production, текст в Development, Fatal без строки подключения (код 1), `dotnet ef` работает; при запуске dll не из её папки appsettings не находится; локальный `appsettings.Development.json` со старой секцией `Logging` теперь ни на что не влияет.
- **2026-12-05 · 2.5 · `test: add integration tests with Testcontainers PostgreSQL`**
  - Решения: один контейнер `postgres:17-alpine` на сборку (assembly fixture xUnit v3), миграции через `MigrateAsync` один раз; очистка — свой `TRUNCATE ... CASCADE` по таблицам модели EF в начале каждого теста, без Respawn; параллельность в IntegrationTests отключена (`Parallelization(Mode = ParallelMode.None)`), UnitTests параллельны; тесты: все поля гостя и согласий, дубль `telegram_user_id` и `quick_resto_customer_id` (проверяются SqlState и имя индекса), два гостя без клиента, каскадное удаление согласий, `/health/ready` = 200 через `WebApplicationFactory` в окружении `Testing` (без user-secrets); настройка контекста вынесена в `DataServiceCollectionExtensions.ConfigureDbContext` — её используют `AddDatabase` и фикстура; убран `--ignore-exit-code 8`; Testcontainers.PostgreSql 4.17.0, Microsoft.AspNetCore.Mvc.Testing 10.0.15.
  - Допущения: —
  - ADR: —
  - Заметки: `DbContextOptions`, полученные из DI, ссылаются на scope, из которого их взяли, — после его закрытия падают с `ObjectDisposedException`; `Program` в .NET 10 публичный без `public partial class Program`; порча миграции (уникальность, каскад) ловится тестами; 53 теста (6 новых).
- **2026-12-05 · 2.4 · `feat(data): apply migrations on startup and add database health check`**
  - Решения: `DatabaseMigrator` — `IHostedService`, регистрируется первым, в своём scope вызывает `MigrateAsync` и логирует применённые миграции; health check БД — `AddDbContextCheck<AppDbContext>` (официальный пакет Microsoft 10.0.15) с тегом `ready`, константа `HealthCheckTags.Ready`; `/health/ready` выполняет только checks с этим тегом, `/health/live` по-прежнему без проверок; БД недоступна при старте — одна попытка, хост падает, перезапуск — restart-политика контейнера; CA1848 и CA1873 отключены (логи — обычные `logger.LogX`, CONVENTIONS 6); тестов в шаге нет, тест старта и `/health/ready` — в шаге 2.5.
  - Допущения: —
  - ADR: —
  - Заметки: CA1873 в .NET 10 срабатывает на любой вызов лога с аргументами, даже на локальную строку (проверено экспериментом); вручную проверено на временной БД: пустая — миграция применена, актуальная — «up to date», БД остановлена при работе — live 200 / ready 503, БД остановлена при старте — «Hosting failed to start»; пароль в логи не попадает.
- **2026-12-05 · 2.3 · `feat(data): map Guest and Consent, add initial migration`**
  - Решения: В-12 закрыт — одна кофейня, `cafe_id` не закладываем; enum в БД как в C# (`PendingLink`), стандартный `HasConversion<string>()`; колонка телефона `phone`, не `phone_e164`; `updated_at` не добавляем (YAGNI); id — `ValueGeneratedNever()`; `quick_resto_customer_id` — частичный уникальный индекс; согласия — отдельная таблица с теневым обязательным FK `guest_id` и `ON DELETE CASCADE`, коллекция через поле `_consents`; явные `ToTable` (для `Consent` без `DbSet` иначе было бы `consent`); миграция применена к локальной БД.
  - Допущения: [Допущение] длины строк: enum — 32 (`EnumMaxLength`), `phone` — 16, `document_version` — 32; [Допущение] `Data/Migrations` — `generated_code = true` в `.editorconfig` (правило добавлено в CONVENTIONS 5).
  - ADR: —
  - Заметки: первая генерация дала `guest_id` nullable — поймано при чтении миграции, исправлено `IsRequired()`; ARCHITECTURE 5.1 и ADR-007 приведены к значениям enum как в C#; проверка чтения/записи всех полей (конвертер `PhoneNumber`, backing field) — в шаге 2.5.
- **2026-12-04 · 2.2 · `feat(data): add AppDbContext with PostgreSQL`**
  - Решения: регистрация в DI — методами-расширениями по областям (`AddDatabase`; правило в CONVENTIONS); `AppDbContext` — `sealed`, primary constructor, `ApplyConfigurationsFromAssembly`; `AddDbContext` (scoped, без пула) + `UseNpgsql` + `UseSnakeCaseNamingConvention`; нет строки подключения — исключение при старте с подсказкой; EF Core 10.x (11.x требует .NET 11); `Microsoft.EntityFrameworkCore.Design` с `PrivateAssets=all`; `dotnet-ef` 10.0.15 — локальный инструмент, манифест в корне (умолчание .NET 10); строка подключения локально — `dotnet user-secrets`.
  - Допущения: —
  - ADR: —
  - Заметки: `dotnet ef dbcontext info` подключается к локальной БД; `user-secrets init` дописал `UserSecretsId` одной строкой с BOM — csproj переписан вручную; без строки подключения приложение падает с понятной ошибкой.
- **2026-12-04 · 2.1 · `chore: add local PostgreSQL via docker compose`**
  - Решения: `postgres:17-alpine` — одна версия локально, в тестах и в проде; compose-проект `coffee-loyalty-bot`, именованный volume `postgres-data`, healthcheck `pg_isready`, порт `127.0.0.1:${POSTGRES_PORT:-5432}`, `restart: unless-stopped`; пароль обязателен (`${POSTGRES_PASSWORD:?...}`), имя БД и пользователь — со значениями по умолчанию; `.env` читает только compose, секреты приложения локально — `dotnet user-secrets` (README и ARCHITECTURE 10.1/10.4 исправлены, там ошибочно говорилось, что приложение читает `.env`).
  - Допущения: —
  - ADR: —
  - Заметки: проверено — PostgreSQL 17.11 healthy, данные переживают перезапуск контейнера; локальный `.env` создан со случайным паролем (не в git).
- **2026-12-04 · 1.2 · `feat(domain): add Guest aggregate with consents`**
  - Решения: поля `Guest` только для регистрации (Id, TelegramUserId, FirstName, Phone, QuickRestoCustomerId, Origin, Status, BotBlockedAt, CreatedAt, Consents); id — `Guid.CreateVersion7(now)`; `FirstName` обрезается от пробелов, не длиннее 64 символов (лимит Telegram); `SubmitContact(phone)` и `LinkToCustomer(customerId, origin)` без параметра времени; согласие на рекламу можно дать в любом статусе, слать рекламу — только `Active`; повтор того же действия — no-op, переход вне порядка — `InvalidOperationException` (правило добавлено в CONVENTIONS); отзыв ставит `RevokedAt`, повторное согласие — новая запись; `Consent` создаётся и отзывается только через `Guest` (`internal`); отложенные поля распределены по шагам 8.3, 9.1, 9.6, 11.3.
  - Допущения: [Допущение] согласие на рекламу при уже активном — no-op даже при новой версии документа; обновление версии решим вместе с юристом (шаг 13.2).
  - ADR: —
  - Заметки: 47 тестов (26 новых); порча проверки статуса и проверки блокировки ловится тестами.
- **2026-12-04 · 1.1 · `feat(domain): add PhoneNumber value object with E.164 normalization`**
  - Решения: libphonenumber-csharp 9.0.44 в Domain; принимаем любой валидный номер любой страны, без «+» — регион RU; `sealed record` с приватным конструктором, `Parse`/`TryParse`, `Value` в E.164; `FormatException` без исходного номера в тексте; `Masked()` оставляет код страны и последние 4 цифры (`+7******4567`); `ToString()` = маска, `DebuggerDisplay` показывает `Value`; приватное статическое поле тоже `_camelCase` (`_util`) по правилу `.editorconfig`; из UnitTests убран временный `--ignore-exit-code 8`.
  - Допущения: —
  - ADR: —
  - Заметки: 21 тест; порча кода (регион US) роняет 5 тестов — тесты проверены; в ARCHITECTURE исправлена сигнатура `FindCustomersByPhoneAsync` (строка E.164, QuickResto не ссылается на Domain).
- **2026-12-04 · 0.6 · `ci: build and test on push and pull request`**
  - Решения: CI на push в `main`, PR и вручную, изменения только в `*.md` не запускают; `ubuntu-latest`, SDK из `global.json`; кэш NuGet через `actions/cache` (ключ — global.json, Directory.Packages.props, csproj, Directory.Build.props); restore → build Release `-warnaserror` → `dotnet format --verify-no-changes` → test; `permissions: contents: read`, `concurrency` с отменой устаревших прогонов, таймаут 15 мин; коммиты без `Co-Authored-By` — правило в CLAUDE.md и CONVENTIONS.
  - Допущения: —
  - ADR: —
  - Заметки: CI реально запустится после пуша; при защите ветки учесть `paths-ignore` (записано в шаг 5.3).
- **2026-12-04 · 0.5 · `chore: add domain, quick resto and test projects`**
  - Решения: проекты Domain и QuickResto без ссылок на другие проекты, App → Domain + QuickResto, UnitTests → Domain + App, IntegrationTests → App + QuickResto; тесты на Microsoft Testing Platform (сначала выбрали VSTest, пересмотрели после проверки — ADR-025); общие настройки и пакеты тестов (`xunit.v3`, `Shouldly`, global using `Xunit`/`Shouldly`) в `tests/Directory.Build.props`; правило суффикса `Async` отключено для тестов в `tests/.editorconfig`; код выхода 8 «ноль тестов» временно игнорируется (UnitTests до 1.1, IntegrationTests до 2.5).
  - Допущения: —
  - ADR: ADR-025.
  - Заметки: версии пакетов на 2026-12-04 — xunit.v3 4.0.4, Shouldly 4.3.0; пробный async-тест без суффикса прошёл и под VSTest, и под MTP.
- **2026-12-04 · 0.4 · `build: add shared build settings and central package management`**
  - Решения: общие свойства (`net10.0`, `LangVersion latest`, Nullable, ImplicitUsings) — в `Directory.Build.props`; только встроенные анализаторы, `AnalysisLevel latest-recommended` + `EnforceCodeStyleInBuild`; `TreatWarningsAsErrors` везде; `GenerateDocumentationFile` ради IDE0005, CS1591 подавлен; Central Package Management включён (пакетов пока нет); в `.editorconfig` ломают сборку file-scoped namespace, лишние using, фигурные скобки, модификаторы доступа, readonly-поля и именование (I-префикс, PascalCase, `_camelCase`, `Async`); `var` и выражения-члены — подсказки; CA1707 и CA2007 отключены; общие файлы показаны в Solution Items.
  - Допущения: [Допущение] lock-файлы NuGet (`packages.lock.json`) не включаем — версии уже зафиксированы в CPM.
  - ADR: —
  - Заметки: правила проверены пробным файлом (IDE0005, IDE0161, IDE1006, CA1822 ломают сборку); конфликт суффикса `Async` с именами тестов — в описании шага 0.5.
- **2026-11-28 · 0.3 · `chore: create solution and web host`**
  - Решения: `global.json` — SDK 10.0.403 с `rollForward: latestFeature`; `.slnx` с папкой `src/`; проект из шаблона `dotnet new web`; `/health/live` на встроенных Health Checks без проверок (`Predicate = _ => false`), чтобы сбой БД или Quick Resto не перезапускал контейнер; локально только HTTP на 5080, без открытия браузера.
  - Допущения: —
  - ADR: —
  - Заметки: `appsettings.Development.json` из шаблона не коммитится (в `.gitignore`).
- **2026-11-28 · 0.2 · `chore: normalize line endings with gitattributes`**
  - Решения: LF везде — в репозитории и в рабочей копии (`* text=auto eol=lf`); `*.cmd`/`*.bat` — CRLF; картинки, архивы, сертификаты, dll — `binary`; перенормализация не понадобилась.
  - Допущения: —
  - ADR: —
  - Заметки: в шаг 0.4 ROADMAP добавлено `end_of_line = lf` для `.editorconfig`.
- **2026-11-28 · 0.1 · `chore: stop tracking IDE files`**
  - Решения: `.idea/` убран из индекса (`git rm -r --cached`), на диске остаётся; В-8 закрыт — коммиты на английском (Д-7 подтверждено); `.gitattributes` — отдельным новым шагом 0.2, шаги 0.2–0.5 стали 0.3–0.6.
  - Допущения: —
  - ADR: —
  - Заметки: —
- **2026-11-28 · подготовка · `chore: keep step decisions in progress journal`**
  - Решения: отдельный лог изменений не заводим — изменения в git log, архитектурные решения в DECISIONS.md, решения шагов в этом журнале; при закрытии шага решения сворачиваются сюда, значимые — в ADR; CHANGELOG.md — к первому релизу.
  - Допущения: —
  - ADR: —
  - Заметки: CHANGELOG — в «Заметках на будущее».
- **2026-11-28 · подготовка · `chore: add project skills and progress log`**
  - Решения: навыки next-step, check, add-migration, quickresto-method, bot-screen, adr; один шаг ROADMAP за запуск; коммит после «да»; контекст между чатами — в PROGRESS.md; ROADMAP актуализируется на каждом шаге.
  - Допущения: [Допущение] все четыре вспомогательных навыка (пользователь не выбрал).
  - ADR: —
  - Заметки: —
- **2026-11-28 · подготовка · `docs: move documentation to docs and add Claude Code rules`**
  - Решения: документы в docs/; правила работы в CLAUDE.md (план → grill-me → маленький шаг → текст коммита одной строкой); навык grill-me.
  - Допущения: —
  - ADR: —
  - Заметки: —
- **2026-11-28 · подготовка · `docs: revise architecture and add project documentation`**
  - Решения: архитектура v2 (три проекта, фичи, состояние в БД, машина состояний Offer и др.), 24 ADR, ROADMAP из 59 шагов.
  - Допущения: Д-1…Д-8 в ARCHITECTURE.md, раздел 18.
  - ADR: ADR-001…ADR-024.
  - Заметки: —
