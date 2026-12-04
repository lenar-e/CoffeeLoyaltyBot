namespace CoffeeLoyaltyBot.Domain.Guests;

/// <summary>Registration stage of a guest. See ARCHITECTURE.md, section 4.2.</summary>
public enum GuestStatus
{
    /// <summary>Gave personal data consent, the bot is waiting for the shared contact.</summary>
    AwaitingContact,

    /// <summary>Contact received, the guest is not linked to a Quick Resto customer yet.</summary>
    PendingLink,

    /// <summary>Linked to a Quick Resto customer.</summary>
    Active,
}
