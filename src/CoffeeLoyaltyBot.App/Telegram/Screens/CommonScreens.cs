namespace CoffeeLoyaltyBot.App.Telegram.Screens;

/// <summary>Screens that do not belong to any one scenario.</summary>
public static class CommonScreens
{
    /// <summary>A reply to a message the bot does not understand: never leave the guest without an answer.</summary>
    public static Screen UnknownInput() =>
        new($"Не понимаю это сообщение. Что умеет бот — /{CommandList.Help}");

    /// <summary>Sent when processing an update failed (ARCHITECTURE 6.1).</summary>
    public static Screen Error() =>
        new("Что-то пошло не так. Попробуйте, пожалуйста, позже.");
}
