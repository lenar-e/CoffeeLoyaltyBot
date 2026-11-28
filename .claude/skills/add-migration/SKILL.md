---
name: add-migration
description: Add or change a persisted entity and create an EF Core migration the project's way - Fluent configuration, snake_case, migration generation, review of generated SQL for data loss and backward compatibility, integration test. Use when a step changes Domain entities, Data/Configurations or the database schema, or when the user says "add migration", "миграция", "/add-migration".
---

# Add migration: изменение схемы БД

Правила: `docs/CONVENTIONS.md` (раздел 5), `docs/ARCHITECTURE.md` (раздел 5), ADR-018.

## 1. Модель

1. **Сущность** в `src/CoffeeLoyaltyBot.Domain/<Area>/`: `private set`, приватный конструктор для EF, изменения состояния — через методы. Никаких атрибутов EF.
2. **Конфигурация** в `src/CoffeeLoyaltyBot.App/Data/Configurations/<Entity>Configuration.cs` (`IEntityTypeConfiguration<T>`, `sealed`):
   - ключ; `uuid` v7 генерирует приложение → `ValueGeneratedNever()`;
   - внешние id Quick Resto — уникальный индекс (основа upsert);
   - enum → `HasConversion<string>().HasMaxLength(...)`;
   - деньги и бонусы → `HasPrecision(12, 2)`;
   - строки → `HasMaxLength`; обязательность — явно;
   - value objects (`PhoneNumber`) → `HasConversion`;
   - коллекции через backing field → `Navigation(...).UsePropertyAccessMode(PropertyAccessMode.Field)`;
   - связи и `OnDelete(DeleteBehavior.Cascade)` для данных гостя (нужно для `/delete`);
   - индексы под реальные запросы из ARCHITECTURE 5.1.
3. Если это новая сущность — добавь `DbSet<T>` в `AppDbContext`. Конфигурации подхватываются через `ApplyConfigurationsFromAssembly`.
4. Имена колонок не задаём руками: работает `UseSnakeCaseNamingConvention()`.

## 2. Генерация

```powershell
dotnet tool restore
dotnet ef migrations add <Name> --project src/CoffeeLoyaltyBot.App --output-dir Data/Migrations
```

Имя — что меняется, PascalCase: `AddOffers`, `AddGuestBotBlockedAt`, `AddOrdersGuestClosedAtIndex`.

## 3. Ревью сгенерированного (обязательно)

Открой файл миграции и посмотри SQL:

```powershell
dotnet ef migrations script <PreviousMigration> <Name> --project src/CoffeeLoyaltyBot.App
```

Проверь и расскажи пользователю, что увидел:
- **Потеря данных:** `DropColumn`, `DropTable`, смена типа. EF часто превращает переименование в drop + add. Если нужно переименование — замени на `RenameColumn` вручную.
- **NOT NULL на существующей таблице:** новая обязательная колонка без `defaultValue` упадёт на непустой таблице. Нужен default или два шага.
- **Обратная совместимость (expand → contract):** предыдущая версия кода должна работать с новой схемой, иначе откат образа сломается. Удаление и переименование колонок — отдельным релизом, после того как код перестал их использовать.
- **Индексы и уникальность** — те, что задумывали; частичные индексы (`HasFilter`) на месте.
- **Snapshot** (`AppDbContextModelSnapshot.cs`) обновлён и входит в коммит.
- В `Down` нет ничего опасного (на проде откатываем образом, а не `Down`, но код должен быть корректным).

## 4. Тест

- Интеграционный тест в `tests/CoffeeLoyaltyBot.IntegrationTests/Data/`: фикстура применяет **все** миграции к пустому PostgreSQL, значит проблемы миграции всплывут сразу.
- Для новой сущности — тест «сохранили → прочитали все поля», для уникальных индексов — тест, что дубль даёт `DbUpdateException`.
- Проверь, что изменений модели без миграции не осталось: `dotnet ef migrations has-pending-model-changes --project src/CoffeeLoyaltyBot.App`.

## 5. Правила

- Миграцию, которая уже в `main`, не редактируем. Ошиблись в локальной, ещё не закоммиченной → `dotnet ef migrations remove --project src/CoffeeLoyaltyBot.App` и сгенерировать заново.
- Миграция коммитится в том же коммите, что и изменение сущности и конфигурации.
- Таблица изменилась → обнови таблицу в `docs/ARCHITECTURE.md`, раздел 5.1.
