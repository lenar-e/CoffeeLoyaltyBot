using CoffeeLoyaltyBot.App.Telegram.Screens;
using Telegram.Bot;
using Telegram.Bot.Types;

namespace CoffeeLoyaltyBot.App.Telegram.Handlers;

/// <summary><c>/start</c>: greets the guest. Step 6.2 turns it into the first registration step.</summary>
public sealed class StartHandler(ITelegramBotClient bot)
{
    public Task HandleAsync(Message message, CancellationToken cancellationToken) =>
        bot.SendScreenAsync(message.Chat.Id, HelpScreen.Welcome(), cancellationToken);
}
