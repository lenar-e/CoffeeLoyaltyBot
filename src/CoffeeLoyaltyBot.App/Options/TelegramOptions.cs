using System.ComponentModel.DataAnnotations;

namespace CoffeeLoyaltyBot.App.Options;

/// <summary>Telegram Bot API settings (configuration section <c>Telegram</c>).</summary>
public sealed class TelegramOptions
{
    public const string SectionName = "Telegram";

    /// <summary>
    /// Bot token from @BotFather. A secret: user-secrets locally, <c>Telegram__BotToken</c> on the server.
    /// The pattern check catches a pasted wrong value; the message never contains the token itself.
    /// </summary>
    [Required]
    [RegularExpression(@"^\d+:[A-Za-z0-9_-]+$", ErrorMessage = "Telegram:BotToken has an invalid format.")]
    public string BotToken { get; init; } = string.Empty;

    /// <summary>
    /// Base URL of the relay to the Bot API (ADR-016). Not set — the official api.telegram.org.
    /// </summary>
    [Url]
    public string? ApiBaseUrl { get; init; }
}
