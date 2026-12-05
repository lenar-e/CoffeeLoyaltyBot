---
name: check
description: Pre-commit verification for this repo - build with warnings as errors, run tests, check formatting, scan the diff for violations of project rules (DateTime.Now, PII in logs, secrets, package versions in csproj, layer dependencies, missing migrations) and review it against docs/CONVENTIONS.md. Use before every commit, at the end of /next-step, or when the user says "check", "проверь", "/check".
---

# Check: проверка перед коммитом

Проверяет **текущие незакоммиченные изменения** (`git diff HEAD` + новые файлы). Внутри `/next-step` найденное сразу исправляется. При самостоятельном запуске — показать отчёт и предложить исправления.

Если какого-то инструмента ещё нет (например, solution не создан до шага 0.3 или нет тестов), пункт помечается «пропущен» с причиной, а не считается провалом.

## 1. Автоматические проверки

Запускай по порядку. Если упала сборка, тесты не запускай.

```powershell
dotnet build -warnaserror
dotnet test --no-build
dotnet format --verify-no-changes
```

- `dotnet test` с интеграционными тестами требует Docker. Если Docker не запущен, так и скажи: не выдавай пропущенные тесты за пройденные.
- Если не проходит `dotnet format`, при работе внутри `/next-step` запусти `dotnet format` и покажи, что поменялось.

## 2. Правила проекта (поиск по изменённым файлам)

Ищи инструментом Grep по изменённым и новым файлам:

| Правило | Что искать | Источник |
|---------|-----------|----------|
| Время только через `TimeProvider` | `DateTime.Now`, `DateTime.UtcNow`, `DateTimeOffset.Now`, `DateTimeOffset.UtcNow` в `src/` | ADR-019 |
| Шаблоны логов без интерполяции | `Log\w*\(\$"` | CONVENTIONS 6 |
| ПДн не логируются | в вызовах `Log*`: `Phone` без `Masked()`, `FirstName`, `Name`, `Text`, `Update`, `Contact`, DTO целиком | CONVENTIONS 6, ARCHITECTURE 11.2 |
| Нет секретов | `BotToken`, `Password`, `Dsn`, `ConnectionStrings` со значениями в `appsettings*.json`; строки вида `\d{8,10}:[A-Za-z0-9_-]{35}` (токен бота); `.env` в индексе | ADR-021 |
| Версии пакетов централизованы | `<PackageReference ... Version=` в `*.csproj` | CONVENTIONS 11 |
| Нет пакетов от более новой .NET | если менялся `Directory.Packages.props`: `dotnet list <проект> package --include-transitive` — нет `Microsoft.*`/`System.*` с мажорной версией больше, чем у `TargetFramework` (кроме `Microsoft.Build.*` — у MSBuild своя нумерация) | CONVENTIONS 11 |
| Domain чистый | в `src/CoffeeLoyaltyBot.Domain`: `Microsoft.EntityFrameworkCore`, `System.Net.Http`, `Telegram.Bot`, `ILogger`, ссылки на другие проекты в `.csproj` | ADR-005 |
| QuickResto не знает о боте | в `src/CoffeeLoyaltyBot.QuickResto`: `CoffeeLoyaltyBot.Domain`, `CoffeeLoyaltyBot.App` | ADR-005 |
| Тонкие обработчики | в `src/CoffeeLoyaltyBot.App/Telegram/Handlers`: `AppDbContext`, `IQuickRestoClient` | ADR-006 |
| Атрибуты EF не в домене | `[Key]`, `[Table`, `[Column`, `[Required]` в `Domain` | CONVENTIONS 5 |
| Блокирующие вызовы | `.Result`, `.Wait()`, `async void` | CONVENTIONS 4 |
| Деньги не в `double` | `double` рядом с `Amount|Total|Balance|Bonus|Discount` | CONVENTIONS 4 |

## 3. Миграции

- Изменились `Domain/**` (свойства сущностей) или `App/Data/Configurations/**`, а новой миграции в `App/Data/Migrations` нет? Проверь, нужна ли она: `dotnet ef migrations has-pending-model-changes --project src/CoffeeLoyaltyBot.App` (EF 8+).
- Изменён файл уже существующей миграции, которая есть в `main`? Это ошибка: нужна новая миграция.

## 4. Ревью diff по CONVENTIONS

Прочитай diff целиком и проверь то, что grep не ловит:
- имена по таблице из CONVENTIONS 3, термины по `docs/GLOSSARY.md`;
- `sealed`, file-scoped namespace, один тип на файл, namespace = папка;
- `CancellationToken` последним параметром и прокинут до конца;
- бизнес-исходы — тип результата, сбои — исключения; нет пустых `catch`;
- нет кода сверх шага, нет абстракций без причины;
- тесты есть на новую логику, имена `Method_Condition_ExpectedResult`;
- тексты для гостей только в `Telegram/Screens/`;
- новая настройка добавлена в `appsettings.json` или `.env.example`;
- в diff нет посторонних файлов (`bin/`, `obj/`, `.idea/`, `.env`, временные файлы).

## 5. Отчёт

```
Проверка
✅ Сборка (-warnaserror)
✅ Тесты: 42 пройдено (интеграционные: 12, Docker запущен)
⚠️ Формат: исправлено dotnet format (2 файла)
❌ ПДн в логах: App/Features/Registration/RegistrationService.cs:57 — логируется phone без Masked()
⏭️ Миграции: изменений модели нет

Ревью:
- RegistrationService.cs:31 — метод 60 строк, стоит выделить поиск клиента
```

Итог одной строкой: «Можно коммитить» или «Нужно исправить: N пунктов».
