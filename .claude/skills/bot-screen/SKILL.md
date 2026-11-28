---
name: bot-screen
description: Add a Telegram bot command, button or screen the project's way - thin handler, screen class with Russian texts and keyboard, route in UpdateRouter, CallbackData constants, logic in a Features service with an explicit result type. Use when a step adds or changes what the bot shows or how it reacts to commands, buttons or contacts, or when the user says "bot screen", "экран бота", "команда бота", "/bot-screen".
---

# Bot screen: команда, кнопка или экран бота

Правила: `docs/ARCHITECTURE.md` (раздел 6), ADR-006, ADR-017, ADR-020.

## 1. Где что лежит

| Что | Где | Отвечает за |
|-----|-----|-------------|
| Логика | `App/Features/<Feature>/<Name>Service.cs` + `<Name>Result.cs` | данные, правила, вызовы БД и Quick Resto |
| Обработчик | `App/Telegram/Handlers/<Name>Handler.cs` | разобрать апдейт → вызвать сервис → выбрать экран → отправить |
| Экран | `App/Telegram/Screens/<Name>Screen.cs` | текст на русском и клавиатура; без логики и I/O |
| Маршрут | `App/Telegram/UpdateRouter.cs` | `switch`: команда / текст кнопки / `callback_data` → обработчик |
| Данные кнопок | `App/Telegram/CallbackData.cs` | константы `area:action[:arg]` |

## 2. Обработчик — тонкий

```csharp
public sealed class BalanceHandler(BalanceService balance, ITelegramSender sender)
{
    public async Task HandleAsync(Message message, CancellationToken cancellationToken)
    {
        var result = await balance.GetAsync(message.From!.Id, cancellationToken);

        var screen = result switch
        {
            BalanceResult.Found found => BalanceScreen.Balance(found),
            BalanceResult.NotRegistered => RegistrationScreens.Welcome(),
            _ => throw new UnreachableException()
        };

        await sender.SendAsync(message.Chat.Id, screen, cancellationToken);
    }
}
```

- В обработчике нет `AppDbContext`, `IQuickRestoClient` и бизнес-условий.
- Все исходы сервиса разобраны в `switch`.
- Состояние диалога — в БД (`guests.status`), не в полях обработчика и не в памяти.
- Обработчик регистрируется в DI как scoped.

## 3. Экран

- Статический класс; методы возвращают модель экрана (текст + разметка), чтобы `TelegramSender` отправлял единообразно.
- Тексты на русском, короткие, на «вы». Эмодзи — как в меню из ARCHITECTURE 6.5.
- `ParseMode.Html`, **любые данные извне** (имя, название напитка) — через `WebUtility.HtmlEncode`.
- Числа и даты — культура `ru-RU`, время — в часовом поясе кофейни (`CafeClock`), не UTC.
- **Reply-клавиатура** — постоянное меню; **inline-кнопки** — действия над конкретным сообщением («Ещё», «Подтвердить»).
- Рекламное сообщение всегда содержит кнопку «Не присылать предложения».

## 4. Кнопки и callback

- `callback_data` ≤ 64 байт: `history:page:2`, `consent:pd`, `delete:confirm`. Только константы и билдеры из `CallbackData`, без строк по месту.
- На каждый callback вызывать `AnswerCallbackQuery`, иначе у гостя «крутятся часики».
- Листание и подтверждения — `EditMessageText` того же сообщения, а не новое сообщение.
- Повторное нажатие той же кнопки не должно ломать ничего: сервис идемпотентен.

## 5. Маршрут

- Команда и текст кнопки меню ведут в один обработчик (`/balance` и «💰 Баланс»).
- Команда, видимая гостям, добавляется в список команд бота (`SetMyCommands`) там, где он задаётся.
- Неизвестный ввод → подсказка с меню, а не молчание.

## 6. Тесты

- Логику тестируем через сервис фичи (интеграционно, на PostgreSQL, с фейковым `IQuickRestoClient`).
- Экраны с нетривиальным форматированием (суммы, даты, пагинация) — юнит-тест на текст.
- Обработчик отдельно не тестируем, если он действительно тонкий.

## 7. Документы

- Новая команда или кнопка → таблица маршрутов (ARCHITECTURE 6.2) и меню (6.5).
- Новый термин → `docs/GLOSSARY.md`.
