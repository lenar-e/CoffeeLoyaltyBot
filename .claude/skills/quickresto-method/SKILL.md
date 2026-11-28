---
name: quickresto-method
description: Add a method to the Quick Resto API client (src/CoffeeLoyaltyBot.QuickResto) based on recorded API findings - contract in bot terms, DTOs, error mapping, retry safety, anonymized WireMock fixtures and tests. Use when a step needs a new Quick Resto call, or when the user says "quick resto method", "метод Quick Resto", "/quickresto-method".
---

# Quick Resto method: новый метод клиента

Правила: `docs/ARCHITECTURE.md` (раздел 7), ADR-011, ADR-005.

## 0. Предусловие: факты, а не догадки

Открой `docs/quickresto/api-notes.md` и `docs/quickresto/samples/`. Для нужной сущности там должны быть: `moduleName`/`className`, HTTP-метод, параметры и фильтры, пример ответа, пагинация, ошибки.

**Если этого нет — остановись.** Предложи сначала проверить запрос на тестовом облаке (`docs/quickresto/requests.http`) и записать результат (шаг 7.0). OpenAPI — только справочник, формы запросов по нему не угадываем.

## 1. Контракт

В `IQuickRestoClient` метод описывается **в терминах бота**, а не API:
- имя — по действию: `FindCustomersByPhoneAsync`, `ListOrdersAsync`, `AddCustomerToGroupAsync`;
- параметры — простые типы (телефон строкой E.164, id, даты `DateTimeOffset`). Проект `QuickResto` не ссылается на `Domain`;
- последний параметр — `CancellationToken cancellationToken`;
- результат — модели ответа проекта (`record` в `Models/`), а не сырой JSON;
- списки с пагинацией — `IAsyncEnumerable<T>`, страницы скрыты внутри.

## 2. Реализация

- DTO в `src/CoffeeLoyaltyBot.QuickResto/Models/`, имена полей через `[JsonPropertyName]`, если они отличаются от C#-стиля. Разбор — `System.Text.Json` с общими опциями клиента.
- `moduleName`, `className`, формат фильтров и телефона — только внутри `QuickRestoClient`.
- Ошибки → `QuickRestoException` с правильным `QuickRestoErrorKind`; непредвиденный ответ → `UnexpectedResponse` (не `NullReferenceException` дальше по коду).
- **Безопасен ли повтор?**
  - чтение (`list`, `read`) — повторяется конвейером устойчивости;
  - `create` / `update` / `remove` — не повторяется автоматически. Подумай, как вызывающий сценарий сделает операцию идемпотентной (поиск перед созданием, проверка членства перед добавлением) и запиши это в XML-doc метода.
- Не логируй тела запросов и ответов: там ПДн. В логе — метод, сущность, код ответа, длительность.

## 3. Тесты (`tests/CoffeeLoyaltyBot.IntegrationTests/QuickResto/`)

- **Фикстура** — реальный ответ из `docs/quickresto/samples/`, **обезличенный**: телефоны вида `+7900000000X`, имена «Тест Тестов», без реальных id карт. Кладётся в `Fixtures/<entity>-<case>.json`.
- WireMock-тесты:
  1. запрос сформирован правильно: путь, метод, Basic-авторизация, `moduleName`/`className`, фильтры;
  2. успешный ответ разобран во все поля модели;
  3. пустой результат;
  4. `401` → `Unauthorized`, `5xx` → `Unavailable`, мусор вместо JSON → `UnexpectedResponse`;
  5. для чтения — повтор после `503`; для изменения — **нет** повтора после `503`;
  6. для пагинации — несколько страниц склеиваются, остановка на последней.

## 4. Документы

- Узнал о API что-то новое → дополни `docs/quickresto/api-notes.md` и сними пометку **[Проверить]** в `docs/ARCHITECTURE.md` (раздел 7).
- Поведение API расходится с ADR (например, скидку группы нельзя менять через API) → навык `adr` и вопрос пользователю.
