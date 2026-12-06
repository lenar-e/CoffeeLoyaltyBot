using CoffeeLoyaltyBot.App.Telegram;
using CoffeeLoyaltyBot.App.Telegram.Screens;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;
using Telegram.Bot;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;

namespace CoffeeLoyaltyBot.UnitTests.Telegram;

public sealed class TelegramPollingServiceTests : IDisposable
{
    private readonly FakeTimeProvider _time = new(new DateTimeOffset(2026, 12, 5, 10, 0, 0, TimeSpan.Zero));
    private readonly FakeTelegramBotClient _bot;
    private readonly CapturingLogger<TelegramPollingService> _logger = new();
    private readonly ServiceProvider _services;
    private readonly TelegramPollingService _service;
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    public TelegramPollingServiceTests()
    {
        _bot = new FakeTelegramBotClient(_time);
        _services = new ServiceCollection()
            .AddLogging()
            .AddSingleton<ITelegramBotClient>(_bot)
            .AddSingleton<ITelegramSender>(serviceProvider => new TelegramSender(
                _bot, TelegramSender.CreateRateLimiter(), serviceProvider.GetRequiredService<ILogger<TelegramSender>>()))
            .AddUpdateHandlers()
            .BuildServiceProvider();
        _service = new TelegramPollingService(
            _bot,
            _services.GetRequiredService<ITelegramSender>(),
            _services.GetRequiredService<IServiceScopeFactory>(),
            _time,
            _logger);
    }

    [Theory]
    [InlineData(0, 5)]
    [InlineData(5, 10)]
    [InlineData(10, 20)]
    [InlineData(40, 60)]
    [InlineData(60, 60)]
    public void NextRetryDelay_PreviousDelay_DoublesUpToOneMinute(int previousSeconds, int expectedSeconds)
    {
        var delay = TelegramPollingService.NextRetryDelay(TimeSpan.FromSeconds(previousSeconds));

        delay.ShouldBe(TimeSpan.FromSeconds(expectedSeconds));
    }

    [Fact]
    public async Task ExecuteAsync_UpdatesReceived_NextRequestConfirmsThemWithOffset()
    {
        _bot.ReturnUpdates(MessageUpdate(10), MessageUpdate(11));

        await _service.StartAsync(_ct);
        await _bot.WaitForCallsAsync(2);
        await _service.StopAsync(_ct);

        _bot.Calls[0].Offset.ShouldBeNull();
        _bot.Calls[1].Offset.ShouldBe(12);
    }

    [Fact]
    public async Task ExecuteAsync_AnyRequest_AsksOnlyForMessagesAndCallbackQueries()
    {
        await _service.StartAsync(_ct);
        await _bot.WaitForCallsAsync(1);
        await _service.StopAsync(_ct);

        _bot.Calls[0].AllowedUpdates.ShouldBe([UpdateType.Message, UpdateType.CallbackQuery]);
    }

    [Fact]
    public async Task ExecuteAsync_GetUpdatesFails_RetriesWithGrowingDelayAndKeepsPolling()
    {
        _bot.Throw(new HttpRequestException("relay is down"));
        _bot.Throw(new HttpRequestException("relay is down"));
        _bot.ReturnUpdates(MessageUpdate(5));

        await _service.StartAsync(_ct);
        await _bot.WaitForCallsAsync(4, () => _time.Advance(TimeSpan.FromSeconds(1)));
        await _service.StopAsync(_ct);

        var calls = _bot.Calls;
        (calls[1].At - calls[0].At).ShouldBeGreaterThanOrEqualTo(TimeSpan.FromSeconds(5));
        (calls[2].At - calls[1].At).ShouldBeGreaterThanOrEqualTo(TimeSpan.FromSeconds(10));
        calls[3].Offset.ShouldBe(6);
    }

    [Fact]
    public async Task StopAsync_WhileWaitingForUpdates_StopsCleanly()
    {
        await _service.StartAsync(_ct);
        await _bot.WaitForCallsAsync(1);

        await _service.StopAsync(_ct);

        _service.ExecuteTask.ShouldNotBeNull().IsCompletedSuccessfully.ShouldBeTrue();
        _logger.Messages.ShouldContain("Telegram polling stopped");
    }

    [Fact]
    public async Task ExecuteAsync_MessageWithPersonalData_LogsOnlyUpdateTypeAndId()
    {
        var update = new Update
        {
            Id = 42,
            Message = new Message { Text = "Анна, мой телефон +79991234567" },
        };
        _bot.ReturnUpdates(update);

        await _service.StartAsync(_ct);
        await _bot.WaitForCallsAsync(2);
        await _service.StopAsync(_ct);

        _logger.Messages.ShouldContain("Received update 42 of type Message");
        _logger.Messages.ShouldAllBe(message => !message.Contains("Анна") && !message.Contains("7999"));
    }

    [Fact]
    public async Task ExecuteAsync_Started_SetsBotCommandList()
    {
        await _service.StartAsync(_ct);
        await _bot.WaitForCallsAsync(1);
        await _service.StopAsync(_ct);

        _bot.CommandLists.ShouldHaveSingleItem().Select(command => command.Command).ShouldBe(["start", "help"]);
    }

    [Fact]
    public async Task ExecuteAsync_HandlerFailsOnOneUpdate_TellsThatGuestAndProcessesNextUpdate()
    {
        _bot.FailNextSendMessage(new HttpRequestException("Telegram is down"));
        _bot.ReturnUpdates(MessageUpdate(1, chatId: 100, text: "/help"), MessageUpdate(2, chatId: 200, text: "/help"));

        await _service.StartAsync(_ct);
        await _bot.WaitForCallsAsync(2);
        await _service.StopAsync(_ct);

        _bot.SentMessages.Select(message => (message.ChatId, message.Text)).ShouldBe(
        [
            (100, CommonScreens.Error().Text),
            (200, HelpScreen.Help().Text),
        ]);
        _bot.Calls[1].Offset.ShouldBe(3);
        _logger.Messages.ShouldContain("Failed to process update 1");
    }

    [Fact]
    public async Task ExecuteAsync_ErrorMessageAlsoFails_LogsAndKeepsPolling()
    {
        _bot.FailNextSendMessage(new HttpRequestException("Telegram is down"));
        _bot.FailNextSendMessage(new HttpRequestException("Telegram is still down"));
        _bot.ReturnUpdates(MessageUpdate(1, chatId: 100, text: "/help"));

        await _service.StartAsync(_ct);
        await _bot.WaitForCallsAsync(2);
        await _service.StopAsync(_ct);

        _bot.SentMessages.ShouldBeEmpty();
        _bot.Calls[1].Offset.ShouldBe(2);
        _logger.Messages.ShouldContain("Failed to send the error message for update 1");
    }

    public void Dispose()
    {
        _service.Dispose();
        _services.Dispose();
        _bot.Dispose();
    }

    private static Update MessageUpdate(int id, long chatId = 100, string text = "hello") => new()
    {
        Id = id,
        Message = new Message { Chat = new Chat { Id = chatId, Type = ChatType.Private }, Text = text },
    };
}
