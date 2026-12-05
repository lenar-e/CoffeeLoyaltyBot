# Соглашения по коду

Правила, по которым пишется и ревьюится код. Если правило мешает, его меняют здесь, а не нарушают молча.
Многое проверяется автоматически: `.editorconfig`, анализаторы .NET и `TreatWarningsAsErrors` в `Directory.Build.props`. Остальное проверяется на code review.

---

## 1. Языки

| Что | Язык |
|-----|------|
| Код: имена типов, методов, переменных, таблиц | английский |
| Комментарии в коде, XML-doc | английский (коротко) |
| Тексты для гостей (экраны бота) | русский, только в `Telegram/Screens/` |
| Документация (`*.md`), ADR | русский |
| Сообщения коммитов | английский, Conventional Commits (см. 9) |
| Сообщения логов | английский |

Термины предметной области переводятся единообразно — см. `GLOSSARY.md` (гость → `Guest`, уснувший → `Churned`, предложение → `Offer`).

---

## 2. Структура решения

```
src/
  CoffeeLoyaltyBot.Domain/        # сущности, value objects, чистые правила
    Guests/                       # Guest, Consent, GuestStatus, ...
    Orders/
    Offers/
    Loyalty/                      # ChurnPolicy, FavoriteDishPolicy
    Common/                       # PhoneNumber и т.п.
  CoffeeLoyaltyBot.QuickResto/    # клиент Quick Resto
  CoffeeLoyaltyBot.App/
    Features/<Feature>/           # сервисы сценариев + их фоновые задачи
    Telegram/                     # адаптер бота
    Data/                         # DbContext, конфигурации, миграции
    Infrastructure/               # сквозные вещи
    Options/
tests/
  CoffeeLoyaltyBot.UnitTests/     # зеркалит структуру src: Domain/Loyalty/ChurnPolicyTests.cs
  CoffeeLoyaltyBot.IntegrationTests/
```

Правила:
- **Регистрация в DI — методами-расширениями по областям** (`Data/DataServiceCollectionExtensions.AddDatabase`, позже `AddTelegram`, `AddQuickRestoClient`…). `Program.cs` остаётся коротким оглавлением. Обязательная настройка не найдена — исключение при старте с подсказкой, где её задать.
- **Один публичный тип — один файл**, имя файла = имя типа. Исключение: маленькие связанные `record` результата сценария можно держать в одном файле (`RegistrationResult.cs` с вариантами).
- **Namespace = путь к папке**: `CoffeeLoyaltyBot.App.Features.Registration`. File-scoped namespaces (`namespace X;`).
- **Зависимости:** `Domain` ни от чего не зависит; `QuickResto` не знает про `Domain` и `App`; в `App` обработчики `Telegram/` вызывают `Features/`, но не `AppDbContext` и не `IQuickRestoClient` напрямую.
- DTO Quick Resto не выходят за пределы сервисов синхронизации и регистрации, сразу маппятся в доменные типы.

---

## 3. Именование

| Что | Правило | Пример |
|-----|---------|--------|
| Типы, методы, свойства, константы | `PascalCase` | `GuestStatus`, `MaxAttempts` |
| Локальные переменные, параметры | `camelCase` | `guestId` |
| Приватные поля | `_camelCase` | `_timeProvider` |
| Интерфейсы | `I` + существительное | `IQuickRestoClient` |
| Асинхронные методы | суффикс `Async` | `FindCustomersByPhoneAsync` |
| Булевы | `Is/Has/Can` | `IsInControlGroup`, `CanReceiveMarketing()` |
| Сервис сценария | `<Существительное>Service` или по действию | `RegistrationService`, `OfferIssuer` |
| Фоновая задача | `<Что>Job` | `SyncJob`, `WinBackJob` |
| Обработчик Telegram | `<Что>Handler` | `BalanceHandler` |
| Настройки | `<Секция>Options` + `const string SectionName` | `LoyaltyOptions` |
| Конфигурация EF | `<Сущность>Configuration` | `GuestConfiguration` |
| Результат сценария | `<Сценарий>Result` | `RegistrationResult` |
| Внешние идентификаторы | префикс источника | `QuickRestoCustomerId`, `TelegramUserId` |
| Таблицы и колонки БД | `snake_case`, таблицы во множественном числе | `guests`, `quick_resto_customer_id` |
| Миграции | что меняется, PascalCase | `AddOffers`, `AddGuestBotBlockedAt` |

Избегаем: `Manager`, `Helper`, `Utils`, `Processor` без уточнения, сокращений (`cust`, `qr` → `customer`, `quickResto`). Исключение — общепринятые сокращения: `Id`, `Dto`, `Http`.

---

## 4. Стиль C#

- **Nullable включён**, предупреждения — ошибки. `!` (null-forgiving) только с комментарием, почему null невозможен.
- **`sealed` по умолчанию** для классов, не предназначенных для наследования.
- **Primary constructors** для внедрения зависимостей в сервисах:
  ```csharp
  public sealed class RegistrationService(
      AppDbContext db,
      IQuickRestoClient quickResto,
      TimeProvider time,
      ILogger<RegistrationService> logger)
  {
      // ...
  }
  ```
  В сущностях домена primary constructors не используем: нужны явные проверки инвариантов и приватный конструктор для EF.
- **`record`** — для DTO, результатов сценариев, value objects. **`class`** — для сущностей с идентичностью.
- **`var`**, когда тип очевиден из правой части; иначе явный тип.
- **Выражения-члены** (`=>`) для однострочных свойств и методов.
- **Коллекции:** наружу отдаём `IReadOnlyList<T>` / `IReadOnlyCollection<T>`; внутри сущности — приватный `List<T>`.
- **Не используем:** `#region`, `dynamic`, `async void` (кроме обработчиков событий), `.Result`/`.Wait()`, `DateTime.Now`/`UtcNow` (только `TimeProvider`, ADR-019), `double` для денег.
- **Магические числа и строки** — в константы или настройки. Пороги бизнес-правил — всегда в `Options`.
- **Комментарии** объясняют «почему», а не «что». Если нужен комментарий «что», переименуйте метод.
- Метод длиннее ~40 строк или с 3+ уровнями вложенности — повод разделить.

### 4.1. Асинхронность
- Все I/O-методы асинхронные и принимают `CancellationToken cancellationToken` **последним параметром**. Токен прокидывается до конца цепочки (EF, HttpClient, Telegram).
- `ConfigureAwait(false)` не пишем: в ASP.NET Core нет `SynchronizationContext`.
- Не создаём `Task.Run` для «распараллеливания» I/O.

### 4.2. Доменные сущности
- Свойства с `private set`; изменение состояния — только через методы с понятными именами (`guest.RevokeMarketingConsent(now)`), которые проверяют инварианты.
- Создание — через статический фабричный метод или конструктор с проверками; приватный конструктор без параметров — для EF.
- Методы принимают текущее время параметром (`DateTimeOffset now`), а не берут его сами. Так домен не зависит от `TimeProvider`.
- Недопустимый переход состояния — `InvalidOperationException` с понятным сообщением. Это баг в вызывающем коде, а не бизнес-исход.
- Повтор того же действия (то же согласие, та же привязка, повторная блокировка) — no-op, без исключения: в Telegram двойные нажатия и повторная доставка апдейтов — норма.

### 4.3. Ошибки
- Ожидаемый бизнес-исход → тип результата (`RegistrationResult.ForeignContact`). Сбой → исключение (ADR-020).
- Ловим исключения только там, где знаем, что с ними делать, или на границе (обработчик апдейта, итерация задачи). `catch (Exception)` — только на границе и всегда с логированием.
- Не глотаем исключения молча. Не используем исключения для управления потоком.

---

## 5. Работа с БД (EF Core)

- Маппинг — только Fluent API в `Data/Configurations/<Entity>Configuration.cs`; атрибуты EF на доменных сущностях запрещены.
- Имена в БД — `snake_case` через `UseSnakeCaseNamingConvention()`; явно имена задаём только в исключительных случаях.
- Enum — строками (`HasConversion<string>()`, значение как в C#: `PendingLink`), длина `EnumMaxLength.Value` (32).
- Деньги и бонусы — `decimal` с `HasPrecision(12, 2)`.
- Чтение для отображения — `AsNoTracking()` и проекция `Select` в нужную модель, а не загрузка сущности целиком.
- Массовые изменения — `ExecuteUpdateAsync` / `ExecuteDeleteAsync`.
- `SaveChangesAsync` вызывает сервис сценария один раз в конце (или явно в нужных точках, если есть внешний вызов между шагами, как в ADR-008).
- Без lazy loading. Связанные данные — явный `Include` или проекция.
- Миграции не редактируются после мержа в `main`. Перед коммитом миграции просматриваем сгенерированный код.
- Миграции лежат в `App/Data/Migrations` и помечены в `.editorconfig` как `generated_code`: правила стиля к ним не применяются, код `dotnet ef` не правим руками.

---

## 6. Логирование

- `ILogger<T>` + шаблоны с именованными параметрами: `logger.LogInformation("Offer {OfferId} sent to guest {GuestId}", offer.Id, guest.Id)`. Без интерполяции `$"..."` в сообщениях логов.
- Имена параметров — `PascalCase`, одинаковые по всему проекту: `GuestId`, `TelegramUserId`, `QuickRestoCustomerId`, `OfferId`, `JobName`.
- **ПДн не логируем**: ни телефонов (только `phone.Masked()`), ни имён, ни текстов сообщений, ни объектов `Update`/DTO целиком.
- Уровни: `Debug` — детали; `Information` — бизнес-события; `Warning` — ожидаемый сбой с повтором; `Error` — нужен человек; `Critical` — приложение не может работать.
- Для частых логов в горячих местах — `[LoggerMessage]` source generator (по необходимости, не везде). Поэтому анализаторы CA1848 и CA1873, требующие его для каждого вызова, отключены в `.editorconfig`.

---

## 7. Тесты

- Фреймворк — xUnit v3, утверждения — Shouldly.
- Тестовый класс — `<ТестируемыйКласс>Tests`, лежит в том же относительном пути, что и класс в `src`.
- Имя теста: `Method_Condition_ExpectedResult`:
  `Evaluate_GuestWithFewerVisitsThanMinimum_IsNotChurned`.
- Тело теста — блоки Arrange / Act / Assert, разделённые пустой строкой (комментарии `// Arrange` не обязательны).
- Один тест — одно поведение. Параметризованные случаи — `[Theory]` + `[InlineData]` / `[MemberData]`.
- Тестовые данные — через маленькие билдеры/фабрики (`GuestBuilder`), а не копипаст конструкторов.
- Время — `FakeTimeProvider` или явный `now` в параметрах. Никаких `Thread.Sleep`/`Task.Delay` в тестах.
- Интеграционные тесты с БД используют общий контейнер PostgreSQL (`PostgresFixture` — assembly fixture, миграции применяются один раз) и очищают данные в начале каждого теста (`ResetAsync` в `InitializeAsync` тестового класса). Параллельность в сборке IntegrationTests отключена. Контекст — `fixture.CreateDbContext()`, по одному на действие, как в приложении.
- Асинхронные вызовы в тестах получают `TestContext.Current.CancellationToken` (иначе предупреждение xUnit1051).
- Тест на баг пишется до исправления и падает без него.

---

## 8. Конфигурация

- Каждая секция — класс `<Name>Options` с `public const string SectionName = "<Name>";` и атрибутами валидации (`[Required]`, `[Range]`).
- Регистрация: `AddOptions<T>().BindConfiguration(T.SectionName).ValidateDataAnnotations().ValidateOnStart()` — все секции в одном месте, `Options/OptionsServiceCollectionExtensions.AddAppOptions`. Правило, которое атрибутом не выразить (существующий часовой пояс), — `.Validate(predicate, message)` рядом; сообщение называет ключ (`Cafe:TimeZone`) и пример правильного значения.
- Поля секции вводятся вместе с фичей, которая их читает (YAGNI).
- Секреты — только из переменных окружения, локально — из `.env` (Development, ADR-026) или `user-secrets`. В `appsettings.json` для секретов нет даже пустых ключей.
- Новая настройка → добавить в `appsettings.json` (если несекретная) или в `.env.example` (если секрет), и описать в `ARCHITECTURE.md` (раздел 10).

---

## 9. Git и коммиты

### 9.1. Ветки
- `main` — всегда собирается и проходит тесты; в него идёт деплой.
- Работа — в ветках `feat/<коротко>`, `fix/<коротко>`, `chore/<коротко>`, `docs/<коротко>`; мерж через PR (squash или rebase — без merge-коммитов).
- Пока разработчик один и идём по `ROADMAP.md`, допустимо коммитить шаги прямо в `main`, если CI зелёный.

### 9.2. Сообщения коммитов — [Conventional Commits](https://www.conventionalcommits.org/)

```
<type>(<scope>): <summary in imperative mood, lowercase, no period>
```

По умолчанию сообщение — **одна строка** до 72 символов, например `chore: stop tracking IDE files`. Тело (что и зачем, перенос по 72 символа) добавляем, только если без него изменение непонятно. Трейлеры вроде `Co-Authored-By` не добавляем.

| type | Когда |
|------|-------|
| `feat` | новая функциональность |
| `fix` | исправление бага |
| `refactor` | изменение кода без изменения поведения |
| `test` | только тесты |
| `docs` | только документация |
| `build` | сборка, зависимости, `Directory.*.props` |
| `ci` | GitHub Actions |
| `chore` | прочее: структура, конфиги, gitignore |

Scope (необязательно) — область: `domain`, `data`, `telegram`, `quickresto`, `registration`, `sync`, `winback`, `reports`.

Примеры:
```
feat(domain): add PhoneNumber value object with E.164 normalization
fix(sync): do not double count orders in daily stats on overlap
build: enable central package management
```

### 9.3. Размер коммита
- **Один коммит — одна логически завершённая небольшая фича или изменение**, затрагивающее несколько файлов. После каждого коммита решение собирается и тесты проходят.
- Не смешиваем в одном коммите рефакторинг и новую функциональность, форматирование и логику.
- Миграция EF коммитится вместе с изменением сущности и конфигурации, которое её породило.

---

## 10. Документация

- Проектная документация лежит в `docs/`; в корне — только `README.md` и `CLAUDE.md`.
- `CLAUDE.md` — краткая выжимка правил для Claude Code. Меняется правило здесь — обновить и `CLAUDE.md`.
- Архитектурное решение, которое трудно отменить или которое неочевидно, оформляем записью в `DECISIONS.md` в том же PR.
- Изменение архитектуры → обновить `ARCHITECTURE.md` в том же PR.
- Завершённый шаг → отметить в `ROADMAP.md` (`[x]`) и поправить его описание, если сделано иначе, чем планировали.
- `docs/PROGRESS.md` — рабочий журнал текущего шага: статус, решения, что осталось. Обновляется по ходу шага и коммитится вместе с ним.
- Новый термин предметной области → `GLOSSARY.md`.
- `README.md` — только как запустить и где что лежит; подробности — в профильных документах.

---

## 11. Зависимости

- Версии пакетов — только в `Directory.Packages.props` (Central Package Management); в `.csproj` — `<PackageReference Include="X" />` без версии.
- Пакеты, которые выпускаются под версию .NET (EF Core, `Microsoft.Extensions.*`, Serilog.AspNetCore/Extensions.Hosting и т.п.), — той же мажорной версии, что и `TargetFramework` (сейчас 10.x). Поддержка `net10.0` в пакете ещё не значит, что он не притянет `Microsoft.Extensions.*` 11.x: смотрим транзитивные зависимости (`dotnet list package --include-transitive`).
- Новая зависимость — осознанное решение: зачем, какая лицензия, жива ли библиотека. Для заметных зависимостей — запись в `DECISIONS.md`.
- Не тянем библиотеку ради одной функции, которую можно написать в 20 строк.
