namespace CoffeeLoyaltyBot.App.Telegram.Screens;

/// <summary>Greeting and "how it works" screens.</summary>
/// <remarks>Draft text: links to the documents come with step 6.1, the final wording with step 13.2.</remarks>
public static class HelpScreen
{
    public static Screen Welcome() =>
        new($"👋 Здравствуйте! Это бот программы лояльности нашей кофейни.\n\n{HelpText()}");

    public static Screen Help() => new(HelpText());

    private static string HelpText() =>
        "ℹ️ <b>Как это работает</b>\n\n"
        + "За покупки в кофейне начисляются бонусы — их считает касса. В боте вы сможете:\n"
        + "• смотреть баланс бонусов;\n"
        + "• видеть историю начислений и списаний;\n"
        + "• получать персональные предложения.\n\n"
        + "Команды:\n"
        + string.Join('\n', CommandList.All.Select(command => $"/{command.Command} — {command.Description}"));
}
