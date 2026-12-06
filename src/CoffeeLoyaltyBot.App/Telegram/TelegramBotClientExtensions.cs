using CoffeeLoyaltyBot.App.Telegram.Screens;
using Telegram.Bot;
using Telegram.Bot.Types.Enums;

namespace CoffeeLoyaltyBot.App.Telegram;

public static class TelegramBotClientExtensions
{
    /// <summary>Sends a screen as a new message. Step 4.4 replaces this with <c>ITelegramSender</c>.</summary>
    public static Task SendScreenAsync(
        this ITelegramBotClient bot, long chatId, Screen screen, CancellationToken cancellationToken) =>
        bot.SendMessage(
            chatId,
            screen.Text,
            ParseMode.Html,
            replyMarkup: screen.Markup,
            cancellationToken: cancellationToken);
}
