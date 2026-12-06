using CoffeeLoyaltyBot.App.Telegram.Handlers;
using CoffeeLoyaltyBot.App.Telegram.Screens;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;

namespace CoffeeLoyaltyBot.App.Telegram;

/// <summary>
/// Picks the handler for an update (ARCHITECTURE 6.2): a plain <c>switch</c> over the update type and the command.
/// Handlers do the work; the router only decides who does it.
/// </summary>
public sealed class UpdateRouter(
    StartHandler start,
    HelpHandler help,
    FallbackHandler fallback,
    ILogger<UpdateRouter> logger)
{
    public Task RouteAsync(Update update, CancellationToken cancellationToken)
    {
        switch (update)
        {
            // Loyalty is personal (balance, phone): the bot talks only in private chats.
            case { Message: { Chat.Type: ChatType.Private } message }:
                return RouteMessageAsync(message, cancellationToken);

            case { CallbackQuery: { } callback }:
                return fallback.HandleCallbackAsync(callback, cancellationToken);

            default:
                logger.LogDebug("Skipped update {UpdateId} of type {UpdateType}", update.Id, update.Type);
                return Task.CompletedTask;
        }
    }

    private Task RouteMessageAsync(Message message, CancellationToken cancellationToken) =>
        ParseCommand(message.Text) switch
        {
            CommandList.Start => start.HandleAsync(message, cancellationToken),
            CommandList.Help => help.HandleAsync(message, cancellationToken),
            _ => fallback.HandleMessageAsync(message, cancellationToken),
        };

    /// <summary>
    /// The command of a message in lower case without the slash, the bot name and arguments:
    /// <c>/start cafe_1</c> → <c>start</c>, <c>/Help@CoffeeBot</c> → <c>help</c>. <c>null</c> if it is not a command.
    /// </summary>
    public static string? ParseCommand(string? text)
    {
        if (text is null || !text.StartsWith('/'))
        {
            return null;
        }

        var command = text.AsSpan(1);

        var end = command.IndexOfAny(' ', '\n', '@');
        if (end >= 0)
        {
            command = command[..end];
        }

        return command.IsEmpty ? null : command.ToString().ToLowerInvariant();
    }
}
