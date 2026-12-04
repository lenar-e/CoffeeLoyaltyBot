namespace CoffeeLoyaltyBot.Domain.Guests;

public enum ConsentType
{
    /// <summary>Consent to personal data processing (152-FZ). Required to use the bot.</summary>
    PersonalData,

    /// <summary>Consent to receive promotional messages (38-FZ). Optional.</summary>
    Marketing,
}
