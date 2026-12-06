namespace CoffeeLoyaltyBot.App.Telegram;

/// <summary>
/// The expected outcomes of sending a message (ADR-020). Failures (network, 5xx, 429 left after retries)
/// are exceptions instead.
/// </summary>
public enum SendResult
{
    Sent,

    /// <summary>
    /// Telegram answered 403: the guest blocked the bot or deleted the account. The caller decides what follows,
    /// for example <c>Guest.MarkBotBlocked</c>.
    /// </summary>
    BotBlocked,
}
