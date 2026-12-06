using System.Net;
using System.Threading.RateLimiting;
using CoffeeLoyaltyBot.App.Telegram.Screens;
using Telegram.Bot;
using Telegram.Bot.Exceptions;
using Telegram.Bot.Types.Enums;

namespace CoffeeLoyaltyBot.App.Telegram;

/// <summary>
/// Sends the bot's messages (ARCHITECTURE 6.4): one rate limit for all chats and 403 as an expected outcome.
/// </summary>
/// <remarks>
/// 429 is retried by the Bot API client itself (<c>RetryThreshold</c>, <c>RetryCount</c> in <c>AddTelegram</c>),
/// so a 429 that reaches this class is a failure and stays an exception.
/// Takes ownership of <paramref name="rateLimiter"/> and disposes it.
/// </remarks>
public sealed class TelegramSender(
    ITelegramBotClient bot,
    RateLimiter rateLimiter,
    ILogger<TelegramSender> logger) : ITelegramSender, IDisposable
{
    // Telegram allows about 30 messages per second in total; a full bucket lets a short burst through.
    private const int MessagesPerSecond = 30;

    // Messages waiting for a token. Senders await one message at a time, so the queue stays short.
    private const int QueueLimit = 1_000;

    /// <summary>A token bucket of 30 messages per second; senders over the limit wait in a queue.</summary>
    public static RateLimiter CreateRateLimiter() =>
        new TokenBucketRateLimiter(new TokenBucketRateLimiterOptions
        {
            TokenLimit = MessagesPerSecond,
            TokensPerPeriod = MessagesPerSecond,
            ReplenishmentPeriod = TimeSpan.FromSeconds(1),
            QueueLimit = QueueLimit,
            QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
            AutoReplenishment = true,
        });

    public async Task<SendResult> SendAsync(long chatId, Screen screen, CancellationToken cancellationToken)
    {
        using var lease = await rateLimiter.AcquireAsync(1, cancellationToken);
        if (!lease.IsAcquired)
        {
            throw new InvalidOperationException("Telegram send queue is full.");
        }

        try
        {
            await bot.SendMessage(
                chatId,
                screen.Text,
                ParseMode.Html,
                replyMarkup: screen.Markup,
                cancellationToken: cancellationToken);
            return SendResult.Sent;
        }
        // Blocked by the user, deactivated account, "can't initiate conversation": the chat is unreachable either way.
        catch (ApiRequestException exception) when (exception.ErrorCode == (int)HttpStatusCode.Forbidden)
        {
            // The chat id is not logged: the update id in the log scope or the caller's guest id identifies it.
            logger.LogInformation("Telegram refused the message with 403: the bot is blocked");
            return SendResult.BotBlocked;
        }
    }

    public void Dispose() => rateLimiter.Dispose();
}
