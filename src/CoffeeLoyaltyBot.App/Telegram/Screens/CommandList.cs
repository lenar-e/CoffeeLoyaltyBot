using Telegram.Bot.Types;

namespace CoffeeLoyaltyBot.App.Telegram.Screens;

/// <summary>Commands the bot understands and the list shown in the Telegram "/" menu.</summary>
public static class CommandList
{
    public const string Start = "start";

    public const string Help = "help";

    /// <summary>Commands visible to guests, in menu order; set with <c>setMyCommands</c> at startup.</summary>
    public static readonly IReadOnlyList<BotCommand> All =
    [
        new BotCommand(Start, "Начать"),
        new BotCommand(Help, "Как это работает"),
    ];
}
