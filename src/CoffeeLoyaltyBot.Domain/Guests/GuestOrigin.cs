namespace CoffeeLoyaltyBot.Domain.Guests;

/// <summary>Whether the Quick Resto customer existed before the guest registered in the bot.</summary>
public enum GuestOrigin
{
    /// <summary>The customer already existed in Quick Resto (for example, created by a barista).</summary>
    Existing,

    /// <summary>The bot created the customer in Quick Resto during registration.</summary>
    CreatedByBot,
}
