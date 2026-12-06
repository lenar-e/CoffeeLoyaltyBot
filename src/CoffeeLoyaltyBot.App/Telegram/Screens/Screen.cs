using Telegram.Bot.Types.ReplyMarkups;

namespace CoffeeLoyaltyBot.App.Telegram.Screens;

/// <summary>
/// What the bot shows: HTML text and an optional keyboard. Screens are built in <c>Telegram/Screens</c>
/// and sent the same way by every handler.
/// </summary>
/// <param name="Text">Message text in Telegram HTML; anything that came from outside must be HTML-encoded.</param>
/// <param name="Markup">Reply or inline keyboard, if the screen has one.</param>
public sealed record Screen(string Text, ReplyMarkup? Markup = null);
