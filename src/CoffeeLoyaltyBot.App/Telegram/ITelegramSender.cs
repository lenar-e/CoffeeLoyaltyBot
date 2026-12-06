using CoffeeLoyaltyBot.App.Telegram.Screens;

namespace CoffeeLoyaltyBot.App.Telegram;

/// <summary>The single way out for the bot's messages (ARCHITECTURE 6.4).</summary>
public interface ITelegramSender
{
    /// <summary>Sends a screen as a new message, keeping within the Telegram rate limit.</summary>
    Task<SendResult> SendAsync(long chatId, Screen screen, CancellationToken cancellationToken);
}
