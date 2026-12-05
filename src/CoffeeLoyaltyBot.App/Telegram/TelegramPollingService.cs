using Telegram.Bot;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;

namespace CoffeeLoyaltyBot.App.Telegram;

/// <summary>
/// Receives updates from Telegram by long polling (ADR-016) and processes them one at a time
/// (ARCHITECTURE.md, section 6.1).
/// </summary>
/// <remarks>
/// <c>getUpdates</c> with <c>offset = last id + 1</c> confirms everything before it, so the offset moves
/// only after an update is processed: if the app stops mid-batch, the rest is delivered again (at-least-once).
/// Updates that arrived during a deploy are kept by Telegram and processed after the start (ADR-010).
/// </remarks>
public sealed class TelegramPollingService(
    ITelegramBotClient bot,
    IServiceScopeFactory scopeFactory,
    TimeProvider timeProvider,
    ILogger<TelegramPollingService> logger) : BackgroundService
{
    /// <summary>The bot reacts only to messages and button presses.</summary>
    public static readonly IReadOnlyList<UpdateType> AllowedUpdates = [UpdateType.Message, UpdateType.CallbackQuery];

    // Telegram holds the request open up to this long when there are no updates.
    private const int LongPollingTimeoutSeconds = 30;

    private static readonly TimeSpan _firstRetryDelay = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan _maxRetryDelay = TimeSpan.FromMinutes(1);

    /// <summary>Pause before retrying a failed <c>getUpdates</c>: 5 s, doubled each time, at most 1 minute.</summary>
    public static TimeSpan NextRetryDelay(TimeSpan previous) =>
        previous <= TimeSpan.Zero
            ? _firstRetryDelay
            : TimeSpan.FromTicks(Math.Min(previous.Ticks * 2, _maxRetryDelay.Ticks));

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        int? offset = null;
        var retryDelay = TimeSpan.Zero;

        logger.LogInformation("Telegram polling started");

        while (!stoppingToken.IsCancellationRequested)
        {
            Update[] updates;
            try
            {
                updates = await bot.GetUpdates(
                    offset,
                    timeout: LongPollingTimeoutSeconds,
                    allowedUpdates: AllowedUpdates,
                    cancellationToken: stoppingToken);
                retryDelay = TimeSpan.Zero;
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                // Network errors, relay outage, 5xx or 429 from Telegram: wait and try again, never stop polling.
                retryDelay = NextRetryDelay(retryDelay);
                logger.LogWarning(exception, "Telegram getUpdates failed, retrying in {RetryDelay}", retryDelay);
                await Task.Delay(retryDelay, timeProvider, stoppingToken);
                continue;
            }

            foreach (var update in updates)
            {
                await ProcessUpdateAsync(update, stoppingToken);
                offset = update.Id + 1;
            }
        }

        logger.LogInformation("Telegram polling stopped");
    }

    private async Task ProcessUpdateAsync(Update update, CancellationToken cancellationToken)
    {
        // Every log line of this update carries its id; the content (texts, names, phones) is never logged.
        using var logScope = logger.BeginScope(new Dictionary<string, object> { ["UpdateId"] = update.Id });
        try
        {
            // Each update gets its own scope: its own AppDbContext and transaction (ARCHITECTURE 6.1).
            // Step 4.2: the UpdateRouter from this scope handles the update.
            await using var scope = scopeFactory.CreateAsyncScope();
            cancellationToken.ThrowIfCancellationRequested();

            logger.LogInformation("Received update {UpdateId} of type {UpdateType}", update.Id, update.Type);
        }
        // Only a shutdown may stop the loop. An HttpClient timeout is also an OperationCanceledException,
        // but without a cancelled token: it is a failure of this update like any other.
        catch (Exception exception) when (!(exception is OperationCanceledException && cancellationToken.IsCancellationRequested))
        {
            // One "poisoned" update must not stop the bot: log it and go on with the next one.
            logger.LogError(exception, "Failed to process update {UpdateId}", update.Id);
        }
    }
}
