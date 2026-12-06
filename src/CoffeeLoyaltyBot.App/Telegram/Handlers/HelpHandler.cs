using CoffeeLoyaltyBot.App.Telegram.Screens;
using Telegram.Bot;
using Telegram.Bot.Types;

namespace CoffeeLoyaltyBot.App.Telegram.Handlers;

/// <summary><c>/help</c>: how the loyalty program works.</summary>
public sealed class HelpHandler(ITelegramBotClient bot)
{
    public Task HandleAsync(Message message, CancellationToken cancellationToken) =>
        bot.SendScreenAsync(message.Chat.Id, HelpScreen.Help(), cancellationToken);
}
