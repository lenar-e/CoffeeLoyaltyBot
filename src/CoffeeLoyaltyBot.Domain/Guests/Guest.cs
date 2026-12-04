using CoffeeLoyaltyBot.Domain.Common;

namespace CoffeeLoyaltyBot.Domain.Guests;

/// <summary>
/// A guest registered in the bot. Aggregate root together with its <see cref="Consent"/> records.
/// State changes only through methods that keep the invariants (ARCHITECTURE.md, section 4.2):
/// repeating the same action is a no-op, an out-of-order transition throws
/// <see cref="InvalidOperationException"/> because it is a bug in the calling code.
/// </summary>
public sealed class Guest
{
    /// <summary>Telegram limits a user's first name to 64 characters.</summary>
    public const int FirstNameMaxLength = 64;

    private readonly List<Consent> _consents = [];

    // For EF Core: properties are populated from the database.
    private Guest()
    {
        FirstName = null!;
    }

    private Guest(long telegramUserId, string firstName, DateTimeOffset now)
    {
        Id = Guid.CreateVersion7(now);
        TelegramUserId = telegramUserId;
        FirstName = firstName;
        Status = GuestStatus.AwaitingContact;
        CreatedAt = now;
    }

    public Guid Id { get; private set; }

    public long TelegramUserId { get; private set; }

    public string FirstName { get; private set; }

    /// <summary>Set when the guest shares their own contact.</summary>
    public PhoneNumber? Phone { get; private set; }

    /// <summary>Set when the guest is linked to a Quick Resto customer.</summary>
    public long? QuickRestoCustomerId { get; private set; }

    /// <summary>Set together with <see cref="QuickRestoCustomerId"/>.</summary>
    public GuestOrigin? Origin { get; private set; }

    public GuestStatus Status { get; private set; }

    /// <summary>When Telegram reported that the guest blocked the bot; <c>null</c> if not blocked.</summary>
    public DateTimeOffset? BotBlockedAt { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public IReadOnlyCollection<Consent> Consents => _consents.AsReadOnly();

    /// <summary>
    /// Starts registration when the guest accepts the personal data consent.
    /// </summary>
    public static Guest StartRegistration(
        long telegramUserId,
        string firstName,
        string personalDataConsentVersion,
        DateTimeOffset now)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(telegramUserId);
        ArgumentException.ThrowIfNullOrWhiteSpace(firstName);
        ArgumentException.ThrowIfNullOrWhiteSpace(personalDataConsentVersion);

        var trimmedFirstName = firstName.Trim();
        if (trimmedFirstName.Length > FirstNameMaxLength)
        {
            throw new ArgumentException(
                $"First name must not be longer than {FirstNameMaxLength} characters.",
                nameof(firstName));
        }

        var guest = new Guest(telegramUserId, trimmedFirstName, now);
        guest._consents.Add(new Consent(ConsentType.PersonalData, personalDataConsentVersion, now));
        return guest;
    }

    /// <summary>Saves the phone from the guest's own shared contact.</summary>
    public void SubmitContact(PhoneNumber phone)
    {
        ArgumentNullException.ThrowIfNull(phone);

        if (Status == GuestStatus.PendingLink && phone == Phone)
        {
            return;
        }

        EnsureStatus(GuestStatus.AwaitingContact, nameof(SubmitContact));

        Phone = phone;
        Status = GuestStatus.PendingLink;
    }

    /// <summary>Links the guest to a Quick Resto customer found or created by phone.</summary>
    public void LinkToCustomer(long quickRestoCustomerId, GuestOrigin origin)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(quickRestoCustomerId);

        if (Status == GuestStatus.Active && QuickRestoCustomerId == quickRestoCustomerId && Origin == origin)
        {
            return;
        }

        EnsureStatus(GuestStatus.PendingLink, nameof(LinkToCustomer));

        QuickRestoCustomerId = quickRestoCustomerId;
        Origin = origin;
        Status = GuestStatus.Active;
    }

    public void GrantMarketingConsent(string documentVersion, DateTimeOffset now)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(documentVersion);

        if (HasActiveConsent(ConsentType.Marketing))
        {
            return;
        }

        _consents.Add(new Consent(ConsentType.Marketing, documentVersion, now));
    }

    /// <summary>Unsubscribes from promotional messages (/stop). The consent record is kept.</summary>
    public void RevokeMarketingConsent(DateTimeOffset now)
    {
        foreach (var consent in _consents.Where(c => c.Type == ConsentType.Marketing && c.IsActive))
        {
            consent.Revoke(now);
        }
    }

    /// <summary>Called when Telegram answers 403: the guest blocked the bot.</summary>
    public void MarkBotBlocked(DateTimeOffset now) => BotBlockedAt ??= now;

    /// <summary>Called when the guest writes to the bot again after blocking it.</summary>
    public void MarkBotUnblocked() => BotBlockedAt = null;

    public bool HasActiveConsent(ConsentType type) =>
        _consents.Any(c => c.Type == type && c.IsActive);

    /// <summary>Whether the bot may send this guest promotional messages.</summary>
    public bool CanReceiveMarketing() =>
        Status == GuestStatus.Active
        && BotBlockedAt is null
        && HasActiveConsent(ConsentType.Marketing);

    private void EnsureStatus(GuestStatus expected, string action)
    {
        if (Status != expected)
        {
            throw new InvalidOperationException(
                $"Cannot {action} for guest {Id} in status {Status}; expected {expected}.");
        }
    }
}
