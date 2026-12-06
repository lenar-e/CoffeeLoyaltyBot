using CoffeeLoyaltyBot.App.Telegram.Screens;
using Telegram.Bot.Types;

namespace CoffeeLoyaltyBot.App.Telegram.Handlers;

/// <summary><c>/help</c>: how the loyalty program works.</summary>
public sealed class HelpHandler(ITelegramSender sender)
{
    public Task HandleAsync(Message message, CancellationToken cancellationToken) =>
        sender.SendAsync(message.Chat.Id, HelpScreen.Help(), cancellationToken);
}
