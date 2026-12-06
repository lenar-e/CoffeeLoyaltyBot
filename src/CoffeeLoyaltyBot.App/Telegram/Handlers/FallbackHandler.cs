using CoffeeLoyaltyBot.App.Telegram.Screens;
using Telegram.Bot;
using Telegram.Bot.Types;

namespace CoffeeLoyaltyBot.App.Telegram.Handlers;

/// <summary>Everything no other handler takes: the guest always gets a reaction.</summary>
public sealed class FallbackHandler(ITelegramSender sender, ITelegramBotClient bot)
{
    /// <summary>An unknown command or text: a hint where to look.</summary>
    public Task HandleMessageAsync(Message message, CancellationToken cancellationToken) =>
        sender.SendAsync(message.Chat.Id, CommonScreens.UnknownInput(), cancellationToken);

    /// <summary>
    /// A button press nobody handles (for example, a button of an older bot version):
    /// answering it stops the loading indicator on the button. It is not a chat message, so it goes past the sender.
    /// </summary>
    public Task HandleCallbackAsync(CallbackQuery callback, CancellationToken cancellationToken) =>
        bot.AnswerCallbackQuery(callback.Id, cancellationToken: cancellationToken);
}
