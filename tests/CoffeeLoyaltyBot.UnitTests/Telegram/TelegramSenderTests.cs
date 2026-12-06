using System.Threading.RateLimiting;
using CoffeeLoyaltyBot.App.Telegram;
using CoffeeLoyaltyBot.App.Telegram.Screens;
using Microsoft.Extensions.Logging.Abstractions;
using Telegram.Bot.Exceptions;
using Telegram.Bot.Types.Enums;

namespace CoffeeLoyaltyBot.UnitTests.Telegram;

public sealed class TelegramSenderTests : IDisposable
{
    private const long ChatId = 100;

    private static readonly Screen _screen = new("<b>Привет</b>");

    private readonly FakeTelegramBotClient _bot = new(TimeProvider.System);
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    [Fact]
    public async Task SendAsync_TelegramAcceptsMessage_ReturnsSentAndSendsHtml()
    {
        using var sender = CreateSender(TelegramSender.CreateRateLimiter());

        var result = await sender.SendAsync(ChatId, _screen, _ct);

        result.ShouldBe(SendResult.Sent);
        _bot.SentMessages.ShouldHaveSingleItem()
            .ShouldBe(new FakeTelegramBotClient.SentMessage(ChatId, "<b>Привет</b>", ParseMode.Html));
    }

    [Fact]
    public async Task SendAsync_TelegramAnswers403_ReturnsBotBlocked()
    {
        using var sender = CreateSender(TelegramSender.CreateRateLimiter());
        _bot.FailNextSendMessage(new ApiRequestException("Forbidden: bot was blocked by the user", 403));

        var result = await sender.SendAsync(ChatId, _screen, _ct);

        result.ShouldBe(SendResult.BotBlocked);
    }

    [Theory]
    [InlineData(400)]
    [InlineData(429)]
    [InlineData(500)]
    public async Task SendAsync_TelegramAnswersOtherError_Throws(int errorCode)
    {
        // 429 reaches the sender only after the Bot API client has used up its own retries: a failure.
        using var sender = CreateSender(TelegramSender.CreateRateLimiter());
        _bot.FailNextSendMessage(new ApiRequestException("error", errorCode));

        var exception = await Should.ThrowAsync<ApiRequestException>(() => sender.SendAsync(ChatId, _screen, _ct));

        exception.ErrorCode.ShouldBe(errorCode);
    }

    [Fact]
    public async Task SendAsync_NoTokensLeft_WaitsUntilBucketIsReplenished()
    {
        var limiter = ManualLimiter(queueLimit: 10);
        using var sender = CreateSender(limiter);
        await sender.SendAsync(ChatId, _screen, _ct);

        var second = sender.SendAsync(ChatId, _screen, _ct);
        await Task.Delay(TimeSpan.FromMilliseconds(50), _ct);
        second.IsCompleted.ShouldBeFalse();
        _bot.SentMessages.Count.ShouldBe(1);

        limiter.TryReplenish();

        (await second).ShouldBe(SendResult.Sent);
        _bot.SentMessages.Count.ShouldBe(2);
    }

    [Fact]
    public async Task SendAsync_QueueIsFull_Throws()
    {
        var limiter = ManualLimiter(queueLimit: 0);
        using var sender = CreateSender(limiter);
        await sender.SendAsync(ChatId, _screen, _ct);

        await Should.ThrowAsync<InvalidOperationException>(() => sender.SendAsync(ChatId, _screen, _ct));

        _bot.SentMessages.Count.ShouldBe(1);
    }

    public void Dispose() => _bot.Dispose();

    private TelegramSender CreateSender(RateLimiter rateLimiter) =>
        new(_bot, rateLimiter, NullLogger<TelegramSender>.Instance);

    /// <summary>
    /// One token, replenished only by <see cref="TokenBucketRateLimiter.TryReplenish"/>. The sender disposes it.
    /// </summary>
    /// <remarks>
    /// <c>TryReplenish</c> still adds nothing until a real <c>ReplenishmentPeriod</c> has passed since the last
    /// replenishment, so the period is one tick: the bucket refills on every call and never by itself.
    /// </remarks>
    private static TokenBucketRateLimiter ManualLimiter(int queueLimit) =>
        new(new TokenBucketRateLimiterOptions
        {
            TokenLimit = 1,
            TokensPerPeriod = 1,
            ReplenishmentPeriod = TimeSpan.FromTicks(1),
            QueueLimit = queueLimit,
            AutoReplenishment = false,
        });
}
