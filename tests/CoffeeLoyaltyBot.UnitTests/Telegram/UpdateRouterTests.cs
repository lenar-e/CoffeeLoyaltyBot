using CoffeeLoyaltyBot.App.Telegram;
using CoffeeLoyaltyBot.App.Telegram.Handlers;
using CoffeeLoyaltyBot.App.Telegram.Screens;
using Microsoft.Extensions.Logging.Abstractions;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;

namespace CoffeeLoyaltyBot.UnitTests.Telegram;

public sealed class UpdateRouterTests : IDisposable
{
    private const long ChatId = 100;

    private readonly FakeTelegramBotClient _bot = new(TimeProvider.System);
    private readonly TelegramSender _sender;
    private readonly UpdateRouter _router;
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    public UpdateRouterTests()
    {
        _sender = new TelegramSender(_bot, TelegramSender.CreateRateLimiter(), NullLogger<TelegramSender>.Instance);
        _router = new UpdateRouter(
            new StartHandler(_sender),
            new HelpHandler(_sender),
            new FallbackHandler(_sender, _bot),
            NullLogger<UpdateRouter>.Instance);
    }

    [Theory]
    [InlineData("/start", "start")]
    [InlineData("/start cafe_1", "start")]
    [InlineData("/help@CoffeeLoyaltyBot", "help")]
    [InlineData("/HELP", "help")]
    [InlineData("/help\nmore text", "help")]
    [InlineData("hello", null)]
    [InlineData("/", null)]
    [InlineData("/@CoffeeLoyaltyBot", null)]
    [InlineData("", null)]
    [InlineData(null, null)]
    public void ParseCommand_Text_ReturnsLowerCaseCommandWithoutBotNameAndArguments(string? text, string? expected)
    {
        UpdateRouter.ParseCommand(text).ShouldBe(expected);
    }

    [Fact]
    public async Task RouteAsync_StartCommand_SendsWelcomeScreen()
    {
        await _router.RouteAsync(PrivateMessage("/start cafe_1"), _ct);

        var sent = _bot.SentMessages.ShouldHaveSingleItem();
        sent.ChatId.ShouldBe(ChatId);
        sent.Text.ShouldBe(HelpScreen.Welcome().Text);
        sent.ParseMode.ShouldBe(ParseMode.Html);
    }

    [Fact]
    public async Task RouteAsync_HelpCommandWithBotName_SendsHelpScreen()
    {
        await _router.RouteAsync(PrivateMessage("/help@CoffeeLoyaltyBot"), _ct);

        _bot.SentMessages.ShouldHaveSingleItem().Text.ShouldBe(HelpScreen.Help().Text);
    }

    [Theory]
    [InlineData("привет")]
    [InlineData("/unknown")]
    [InlineData(null)]
    public async Task RouteAsync_UnknownInput_SendsHint(string? text)
    {
        await _router.RouteAsync(PrivateMessage(text), _ct);

        _bot.SentMessages.ShouldHaveSingleItem().Text.ShouldBe(CommonScreens.UnknownInput().Text);
    }

    [Theory]
    [InlineData(ChatType.Group)]
    [InlineData(ChatType.Supergroup)]
    [InlineData(ChatType.Channel)]
    public async Task RouteAsync_MessageOutsidePrivateChat_SendsNothing(ChatType chatType)
    {
        var update = new Update
        {
            Id = 1,
            Message = new Message { Chat = new Chat { Id = ChatId, Type = chatType }, Text = "/help" },
        };

        await _router.RouteAsync(update, _ct);

        _bot.SentMessages.ShouldBeEmpty();
    }

    [Fact]
    public async Task RouteAsync_UnknownButtonPress_AnswersCallback()
    {
        var update = new Update { Id = 1, CallbackQuery = new CallbackQuery { Id = "callback-1", Data = "old:button" } };

        await _router.RouteAsync(update, _ct);

        _bot.AnsweredCallbacks.ShouldBe(["callback-1"]);
        _bot.SentMessages.ShouldBeEmpty();
    }

    [Fact]
    public void HelpScreen_Help_ListsEveryBotCommand()
    {
        var text = HelpScreen.Help().Text;

        CommandList.All.ShouldAllBe(command => text.Contains($"/{command.Command} — {command.Description}"));
    }

    public void Dispose()
    {
        _sender.Dispose();
        _bot.Dispose();
    }

    private static Update PrivateMessage(string? text) => new()
    {
        Id = 1,
        Message = new Message { Chat = new Chat { Id = ChatId, Type = ChatType.Private }, Text = text },
    };
}
